using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OrdersApi.Data;
using OrdersApi.Orders;

namespace OrdersApi.Tests;

public sealed class OrdersApiTests : IDisposable
{
    private const string JwtKey = "clave-solo-para-pruebas-de-32-bytes-o-mas";
    private readonly TestDatabase _database = new();
    private readonly WebApplicationFactory<Program> _api;

    public OrdersApiTests()
    {
        _api = new WebApplicationFactory<Program>().WithWebHostBuilder(web =>
        {
            web.UseEnvironment("Production");
            web.UseSetting("Jwt:Key", JwtKey);
            web.UseSetting("Logging:LogLevel:Default", "None");
            web.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<OrdersDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<OrdersDbContext>>();
                services.RemoveAll<IHostedService>(); // El ciclo se prueba llamándolo directamente.
                services.AddDbContext<OrdersDbContext>(_database.Configure);
            });
        });
        using var scope = _api.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<OrdersDbContext>().Database.EnsureCreated();
    }

    public void Dispose()
    {
        _api.Dispose();
        _database.Dispose();
    }

    // ---------- Procesamiento en segundo plano ----------

    [Fact]
    public async Task ProcessPendingAsync_WithPendingOrders_ProcessesThemOnce()
    {
        await PostOrderAsync(CreateCustomerClient(1), "k1", "REF-1", 50m);
        using var processor = new OrderProcessor(
            _api.Services.GetRequiredService<IServiceScopeFactory>(), NullLogger<OrderProcessor>.Instance);

        Assert.Equal(1, await processor.ProcessPendingAsync(default));
        Assert.Equal(0, await processor.ProcessPendingAsync(default));
    }

    [Fact]
    public void HostedService_WithInjectedDbContext_FailsScopeValidation()
    {
        var services = new ServiceCollection();
        services.AddDbContext<OrdersDbContext>(_database.Configure);
        services.AddHostedService<InvalidProcessor>();
        using var provider = services.BuildServiceProvider(validateScopes: true);

        var error = Assert.Throws<InvalidOperationException>(() => provider.GetServices<IHostedService>().ToList());
        Assert.Contains("scoped", error.Message);
    }

    private sealed class InvalidProcessor(OrdersDbContext db) : BackgroundService
    {
        protected override Task ExecuteAsync(CancellationToken ct) => db.Orders.CountAsync(ct);
    }

    // ---------- Registro e idempotencia ----------

    [Fact]
    public async Task CreateOrder_WhenRetried_ReturnsSameResponseWithoutDuplicating()
    {
        var client = CreateCustomerClient(1);
        var first = await PostOrderAsync(client, "k1", "REF-1", 50m);
        var second = await PostOrderAsync(client, "k1", "REF-1", 50m);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.True(second.Headers.Contains("Idempotency-Replayed"));
        Assert.Equal(await first.Content.ReadAsStringAsync(), await second.Content.ReadAsStringAsync());
        Assert.Equal(1, await CountOrdersAsync());
    }

    [Fact]
    public async Task CreateOrder_WithTwentyConcurrentRetries_CreatesSingleOrder()
    {
        var client = CreateCustomerClient(1);
        var responses = await Task.WhenAll(
            Enumerable.Range(0, 20).Select(_ => PostOrderAsync(client, "k1", "REF-1", 50m)));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        Assert.Single(responses, r => !r.Headers.Contains("Idempotency-Replayed"));
        Assert.Equal(1, await CountOrdersAsync());
    }

    [Fact]
    public async Task CreateOrder_WithSameReferenceAndDifferentKeys_CreatesOneAndRejectsRest()
    {
        var client = CreateCustomerClient(1);
        var responses = await Task.WhenAll(
            Enumerable.Range(0, 10).Select(i => PostOrderAsync(client, $"k{i}", "REF-1", 50m)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(9, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(1, await CountOrdersAsync());
    }

    [Fact]
    public async Task CreateOrder_WhenKeyIsReusedWithDifferentData_Returns422()
    {
        var client = CreateCustomerClient(1);
        await PostOrderAsync(client, "k1", "REF-1", 50m);
        var response = await PostOrderAsync(client, "k1", "REF-1", 999m);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Theory]
    [InlineData(null, "REF-1", 50)]
    [InlineData("k1", "", 50)]
    [InlineData("k1", "REF-1", 0)]
    [InlineData("k1", "REF-1", 10.999)]
    public async Task CreateOrder_WithInvalidData_Returns400(string? key, string reference, decimal total)
    {
        var response = await PostOrderAsync(CreateCustomerClient(1), key, reference, total);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---------- Consulta y autorización ----------

    [Fact]
    public async Task ListOrders_ForOwnCustomer_ReturnsOnlyOwnOrders()
    {
        await PostOrderAsync(CreateCustomerClient(1), "k1", "DE-UNO", 50m);
        await PostOrderAsync(CreateCustomerClient(2), "k1", "DE-DOS", 60m);

        var orders = await CreateCustomerClient(1).GetFromJsonAsync<OrderPage>("/api/customers/1/orders");
        Assert.Equal("DE-UNO", Assert.Single(orders!.Items).Reference);
    }

    [Fact]
    public async Task ListOrders_ForAnotherCustomer_Returns404()
    {
        await PostOrderAsync(CreateCustomerClient(2), "k1", "DE-DOS", 60m);
        Assert.Equal(HttpStatusCode.NotFound, (await CreateCustomerClient(1).GetAsync("/api/customers/2/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CreateCustomerClient(1).GetAsync("/api/customers/999/orders")).StatusCode);
    }

    [Fact]
    public async Task ListOrders_WithoutValidToken_Returns401()
    {
        var url = "/api/customers/1/orders";
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.CreateClient().GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await CreateCustomerClient(1, key: "otra-clave-que-no-es-la-del-servidor-123").GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await CreateCustomerClient(1, expiresAt: DateTime.UtcNow.AddHours(-1)).GetAsync(url)).StatusCode);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=101")]
    public async Task ListOrders_WithPagingOutOfRange_Returns400(string query) =>
        Assert.Equal(HttpStatusCode.BadRequest,
            (await CreateCustomerClient(1).GetAsync($"/api/customers/1/orders?{query}")).StatusCode);

    [Fact]
    public async Task ListOrders_AcrossPages_NeitherRepeatsNorSkipsOrders()
    {
        var client = CreateCustomerClient(1);
        for (var i = 1; i <= 5; i++)
            await PostOrderAsync(client, $"k{i}", $"REF-{i}", 50m);

        var pages = new List<OrderPage>();
        for (var page = 1; page <= 3; page++)
            pages.Add((await client.GetFromJsonAsync<OrderPage>($"/api/customers/1/orders?page={page}&pageSize=2"))!);

        Assert.Equal(["REF-5", "REF-4", "REF-3", "REF-2", "REF-1"], pages.SelectMany(p => p.Items).Select(p => p.Reference));
        Assert.Equal([true, true, false], pages.Select(p => p.HasMore));
    }

    // ---------- Modo demo ----------

    [Fact]
    public async Task DemoSession_InProductionWhenDisabled_Returns404()
    {
        var response = await _api.CreateClient().PostAsJsonAsync("/api/demo/session", new { customerId = 15 });
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DemoSession_WhenPublic_RequiresAccessCode()
    {
        await using var demo = _api.WithWebHostBuilder(web =>
        {
            web.UseSetting("Demo:Enabled", "true");
            web.UseSetting("Demo:AccessCode", "codigo-de-prueba");
        });
        var http = demo.CreateClient();

        async Task<HttpStatusCode> LoginAsync(string? accessCode) =>
            (await http.PostAsJsonAsync("/api/demo/session", new { customerId = 15, accessCode })).StatusCode;

        Assert.Equal(HttpStatusCode.Forbidden, await LoginAsync(null));
        Assert.Equal(HttpStatusCode.Forbidden, await LoginAsync("otro-codigo"));
        Assert.Equal(HttpStatusCode.OK, await LoginAsync("codigo-de-prueba"));
    }

    [Fact]
    public void DemoMode_WhenPublicWithoutAccessCode_FailsToStart()
    {
        using var demo = _api.WithWebHostBuilder(web => web.UseSetting("Demo:Enabled", "true"));
        Assert.Throws<InvalidOperationException>(() => demo.CreateClient());
    }

    // ---------- Ayudas ----------

    private HttpClient CreateCustomerClient(int customerId, string key = JwtKey, DateTime? expiresAt = null)
    {
        var expires = expiresAt ?? DateTime.UtcNow.AddMinutes(5);
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "orders-api",
            Audience = "orders-web",
            NotBefore = expires.AddHours(-1),
            IssuedAt = expires.AddHours(-1),
            Expires = expires,
            Subject = new ClaimsIdentity([new Claim("customer_id", customerId.ToString())]),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256)
        });
        var http = _api.CreateClient();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return http;
    }

    private static Task<HttpResponseMessage> PostOrderAsync(HttpClient http, string? key, string reference, decimal total)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/orders")
        {
            Content = JsonContent.Create(new CreateOrderRequest(reference, total))
        };
        if (key is not null) request.Headers.Add("Idempotency-Key", key);
        return http.SendAsync(request);
    }

    private async Task<int> CountOrdersAsync()
    {
        using var scope = _api.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<OrdersDbContext>().Orders.CountAsync();
    }
}
