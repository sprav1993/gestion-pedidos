using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OrderManagement.Api.Auth;
using OrderManagement.Api.BackgroundJobs;
using OrderManagement.Api.Orders;
using OrderManagement.Api.Users;
using OrderManagement.Application.Auth;
using OrderManagement.Application.Orders;
using OrderManagement.Application.Users;
using OrderManagement.Domain.Orders;
using OrderManagement.Infrastructure.Persistence;

namespace OrderManagement.Tests;

public sealed class OrdersApiTests : IDisposable
{
    private const string JwtKey = "clave-solo-para-pruebas-de-32-bytes-o-mas";
    private const string DemoPassword = "contraseña-de-prueba";
    private const string AdminPassword = "contraseña-de-admin";
    private readonly TestDatabase _database = new();
    private readonly AdjustableClock _clock = new();
    private readonly WebApplicationFactory<Program> _api;

    public OrdersApiTests()
    {
        _api = new WebApplicationFactory<Program>().WithWebHostBuilder(web =>
        {
            web.UseEnvironment("Production");
            web.UseSetting("Jwt:Key", JwtKey);
            web.UseSetting("Logging:LogLevel:Default", "None");
            web.UseSetting("ConnectionStrings:Orders", _database.ConnectionString);
            // El ciclo se prueba llamándolo directamente.
            web.ConfigureServices(services => services
                .RemoveAll<IHostedService>()
                .AddSingleton<TimeProvider>(_clock));
        });
    }

    public void Dispose()
    {
        _api.Dispose();
        _database.Dispose();
    }

    // ---------- Procesamiento en segundo plano ----------

    [Fact]
    public async Task ProcessPendingAsync_AfterChangeWindow_ProcessesThemOnce()
    {
        var client = CreateCustomerClient(1);
        await PostOrderAsync(client, "k1", "REF-1", 50m);
        var cancelled = await CreateOrderAsync(client, "REF-2");
        await CancelAsync(client, cancelled.Id, cancelled.Version);
        using var processor = new OrderProcessor(
            _api.Services.GetRequiredService<IServiceScopeFactory>(), NullLogger<OrderProcessor>.Instance);

        Assert.Equal(0, await processor.ProcessPendingAsync(default));
        _clock.Offset = OrderService.ChangeWindow;
        Assert.Equal(1, await processor.ProcessPendingAsync(default));
        Assert.Equal(0, await processor.ProcessPendingAsync(default));
    }

    [Fact]
    public void HostedService_WithInjectedDbContext_FailsScopeValidation()
    {
        var services = new ServiceCollection();
        services.AddDbContext<OrdersDbContext>(options => options.UseNpgsql(_database.ConnectionString));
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
    [InlineData("status=Otro")]
    public async Task ListOrders_WithInvalidQuery_Returns400(string query) =>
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

    [Theory]
    [InlineData("status=Cancelled", new[] { "VALE-2" })]
    [InlineData("reference=vale", new[] { "VALE-2", "VALE-1" })]
    [InlineData("reference=vale&status=Pending", new[] { "VALE-1" })]
    [InlineData("reference=%25", new string[0])]
    [InlineData("status=&reference=", new[] { "OTRO", "VALE-2", "VALE-1" })]
    public async Task ListOrders_WithFilters_ReturnsMatches(string query, string[] expected)
    {
        var client = CreateCustomerClient(1);
        await CreateOrderAsync(client, "VALE-1");
        var cancelled = await CreateOrderAsync(client, "VALE-2");
        await CancelAsync(client, cancelled.Id, cancelled.Version);
        await CreateOrderAsync(client, "OTRO");

        var page = await client.GetFromJsonAsync<OrderPage>($"/api/customers/1/orders?{query}");
        Assert.Equal(expected, page!.Items.Select(o => o.Reference));
    }

    // ---------- Edición, anulación y concurrencia ----------

    [Fact]
    public async Task UpdateOrder_WithCurrentVersion_SavesAndChangesVersion()
    {
        var client = CreateCustomerClient(1);
        var order = await CreateOrderAsync(client, "REF-1");

        var response = await UpdateAsync(client, order.Id, " REF-9 ", 75.5m, order.Version);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = (await response.Content.ReadFromJsonAsync<OrderDetailDto>())!;
        Assert.Equal(("REF-9", 75.5m), (updated.Reference, updated.Total));
        Assert.NotEqual(order.Version, updated.Version);
        Assert.NotNull(updated.UpdatedAt);
        Assert.Equal(updated, await client.GetFromJsonAsync<OrderDetailDto>($"/api/orders/{order.Id}"));
    }

    [Fact]
    public async Task ChangeOrder_WithStaleVersion_Returns409AndKeepsFirstChange()
    {
        var client = CreateCustomerClient(1);
        var order = await CreateOrderAsync(client, "REF-1");
        await UpdateAsync(client, order.Id, "REF-1", 60m, order.Version);

        await AssertConflictAsync("version_conflict", await UpdateAsync(client, order.Id, "REF-1", 70m, order.Version));
        await AssertConflictAsync("version_conflict", await CancelAsync(client, order.Id, order.Version));

        var saved = await client.GetFromJsonAsync<OrderDetailDto>($"/api/orders/{order.Id}");
        Assert.Equal((60m, OrderStatus.Pending), (saved!.Total, saved.Status));
    }

    [Fact]
    public async Task UpdateOrder_WithTenConcurrentChanges_SavesOnlyOne()
    {
        var client = CreateCustomerClient(1);
        var order = await CreateOrderAsync(client, "REF-1");

        var responses = await Task.WhenAll(
            Enumerable.Range(1, 10).Select(i => UpdateAsync(client, order.Id, "REF-1", 100m + i, order.Version)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(9, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task ChangeOrder_WhenNotPending_Returns409()
    {
        var client = CreateCustomerClient(1);
        var order = await CreateOrderAsync(client, "REF-1");
        var response = await CancelAsync(client, order.Id, order.Version);
        var cancelled = (await response.Content.ReadFromJsonAsync<OrderDetailDto>())!;
        Assert.Equal(OrderStatus.Cancelled, cancelled.Status);

        await AssertConflictAsync("not_pending", await UpdateAsync(client, order.Id, "REF-1", 70m, cancelled.Version));
        await AssertConflictAsync("not_pending", await CancelAsync(client, order.Id, cancelled.Version));
    }

    [Fact]
    public async Task UpdateOrder_WithReferenceOfAnotherOrder_Returns409()
    {
        var client = CreateCustomerClient(1);
        await CreateOrderAsync(client, "REF-1");
        var order = await CreateOrderAsync(client, "REF-2");
        await AssertConflictAsync(
            "duplicate_reference", await UpdateAsync(client, order.Id, "REF-1", 50m, order.Version));
    }

    [Fact]
    public async Task UpdateOrder_WithInvalidData_Returns400()
    {
        var client = CreateCustomerClient(1);
        var order = await CreateOrderAsync(client, "REF-1");
        Assert.Equal(HttpStatusCode.BadRequest, (await UpdateAsync(client, order.Id, "", 0m, order.Version)).StatusCode);
    }

    [Fact]
    public async Task Order_OfAnotherCustomer_Returns404InEveryOperation()
    {
        var order = await CreateOrderAsync(CreateCustomerClient(1), "REF-1");
        var intruder = CreateCustomerClient(2);

        Assert.Equal(HttpStatusCode.NotFound, (await intruder.GetAsync($"/api/orders/{order.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await UpdateAsync(intruder, order.Id, "REF-1", 1m, order.Version)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CancelAsync(intruder, order.Id, order.Version)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await _api.CreateClient().GetAsync($"/api/orders/{order.Id}")).StatusCode);
    }

    // ---------- Ingreso ----------

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsTokenLimitedToOwnCustomer()
    {
        await using var demo = CreateDemoApi();
        var http = demo.CreateClient();

        var response = await PostLoginAsync(http, " Evaluador ", DemoPassword);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = (await response.Content.ReadFromJsonAsync<LoginResponse>())!;
        Assert.Equal((15, "Evaluador"), (login.CustomerId, login.FullName));

        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/customers/15/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync("/api/customers/16/orders")).StatusCode);
    }

    [Theory]
    [InlineData("evaluador", "otra-contraseña")]
    [InlineData("no-existe", DemoPassword)]
    [InlineData("evaluador", "")]
    [InlineData(null, null)]
    public async Task Login_WithInvalidCredentials_Returns401(string? username, string? password)
    {
        await using var demo = CreateDemoApi();
        var response = await PostLoginAsync(demo.CreateClient(), username, password);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithTooManyAttempts_Returns429()
    {
        var http = _api.CreateClient();
        for (var i = 0; i < 20; i++)
            await PostLoginAsync(http, "evaluador", "");
        Assert.Equal(HttpStatusCode.TooManyRequests, (await PostLoginAsync(http, "evaluador", "")).StatusCode);
    }

    [Fact]
    public async Task DemoMode_WhenEnabled_StoresHashedPasswords()
    {
        await using var demo = CreateDemoApi();
        using var scope = demo.Services.CreateScope();
        var users = await scope.ServiceProvider.GetRequiredService<OrdersDbContext>().Users.ToListAsync();
        Assert.Equal(["admin", "cliente", "evaluador"], users.Select(u => u.Username).Order());
        Assert.All(users, u => Assert.NotEmpty(u.PasswordHash));
        Assert.All(users, u => Assert.DoesNotContain("contraseña", u.PasswordHash));
    }

    [Fact]
    public async Task DemoMode_InProductionByDefault_CreatesNoUsers()
    {
        using var scope = _api.Services.CreateScope();
        Assert.False(await scope.ServiceProvider.GetRequiredService<OrdersDbContext>().Users.AnyAsync());
    }

    [Fact]
    public void DemoMode_WithoutPassword_FailsToStart()
    {
        using var demo = CreateDemoApi(password: "");
        Assert.Throws<InvalidOperationException>(() => demo.CreateClient());
    }

    // ---------- Usuarios ----------

    [Fact]
    public async Task CreateUser_AsAdmin_AllowsLoginWithOwnPassword()
    {
        await using var demo = CreateDemoApi();
        var admin = await LoginAsync(demo, "admin", AdminPassword);

        var response = await admin.PostAsJsonAsync("/api/users", NewUser(" Ana.Perez "));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.DoesNotContain("password", await response.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);

        var user = await LoginAsync(demo, "ana.perez", "clave-propia");
        Assert.Equal(HttpStatusCode.OK, (await user.GetAsync("/api/customers/17/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await PostLoginAsync(demo.CreateClient(), "ana.perez", DemoPassword)).StatusCode);
        Assert.Equal(4, (await admin.GetFromJsonAsync<UserDto[]>("/api/users"))!.Length);
    }

    [Fact]
    public async Task Users_WithoutAdminRole_AreForbidden()
    {
        await using var demo = CreateDemoApi();
        var customer = await LoginAsync(demo, "evaluador", DemoPassword);

        Assert.Equal(HttpStatusCode.Forbidden, (await customer.GetAsync("/api/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await customer.PostAsJsonAsync("/api/users", NewUser("otro"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await demo.CreateClient().GetAsync("/api/users")).StatusCode);
    }

    [Fact]
    public async Task CreateUser_WithExistingUsername_Returns409()
    {
        await using var demo = CreateDemoApi();
        var admin = await LoginAsync(demo, "admin", AdminPassword);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync("/api/users", NewUser("EVALUADOR"))).StatusCode);
    }

    [Fact]
    public async Task CreateUser_WithInvalidData_Returns400ForEachField()
    {
        await using var demo = CreateDemoApi();
        var admin = await LoginAsync(demo, "admin", AdminPassword);

        var response = await admin.PostAsJsonAsync("/api/users", new CreateUserRequest("a b", " ", "12345", 0));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = (await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>())!;
        Assert.Equal(["customerId", "fullName", "password", "username"], problem.Errors.Keys.Order());
    }

    [Fact]
    public async Task ChangePassword_AsAdmin_ReplacesThePreviousOne()
    {
        await using var demo = CreateDemoApi();
        var admin = await LoginAsync(demo, "admin", AdminPassword);
        var users = (await admin.GetFromJsonAsync<UserDto[]>("/api/users"))!;
        var url = $"/api/users/{users.Single(u => u.Username == "cliente").Id}/password";

        Assert.Equal(HttpStatusCode.NoContent,
            (await admin.PutAsJsonAsync(url, new ChangePasswordRequest("clave-nueva"))).StatusCode);

        await LoginAsync(demo, "cliente", "clave-nueva");
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await PostLoginAsync(demo.CreateClient(), "cliente", DemoPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.PutAsJsonAsync(url, new ChangePasswordRequest("corta"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await admin.PutAsJsonAsync("/api/users/9999/password", new ChangePasswordRequest("clave-nueva"))).StatusCode);
    }

    [Fact]
    public async Task Admin_HasNoOrders()
    {
        await using var demo = CreateDemoApi();
        var admin = await LoginAsync(demo, "admin", AdminPassword);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/customers/15/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await PostOrderAsync(admin, "k1", "REF-1", 50m)).StatusCode);
    }

    [Fact]
    public async Task InitialAdmin_OnRestart_KeepsExistingData()
    {
        await using (var firstRun = CreateDemoApi())
        {
            var admin = await LoginAsync(firstRun, "admin", AdminPassword);
            await admin.PostAsJsonAsync("/api/users", NewUser("nuevo"));
        }

        await using var secondRun = CreateDemoApi();
        await LoginAsync(secondRun, "nuevo", "clave-propia");
        using var scope = secondRun.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        Assert.Equal((4, 26), (await db.Users.CountAsync(), await db.Orders.CountAsync()));
    }

    // ---------- Ayudas ----------

    private static CreateUserRequest NewUser(string username) => new(username, "Usuario nuevo", "clave-propia", 17);

    private static async Task<HttpClient> LoginAsync(WebApplicationFactory<Program> api, string username, string password)
    {
        var http = api.CreateClient();
        var response = await PostLoginAsync(http, username, password);
        var login = (await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<LoginResponse>())!;
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return http;
    }

    private WebApplicationFactory<Program> CreateDemoApi(string password = DemoPassword) =>
        _api.WithWebHostBuilder(web =>
        {
            web.UseSetting("Demo:Enabled", "true");
            web.UseSetting("Demo:Password", password);
            web.UseSetting("Admin:Password", AdminPassword);
        });

    private static Task<HttpResponseMessage> PostLoginAsync(HttpClient http, string? username, string? password) =>
        http.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, password));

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

    private static async Task<OrderDetailDto> CreateOrderAsync(HttpClient http, string reference)
    {
        var response = await PostOrderAsync(http, Guid.NewGuid().ToString(), reference, 50m);
        return (await http.GetFromJsonAsync<OrderDetailDto>(response.EnsureSuccessStatusCode().Headers.Location))!;
    }

    private static Task<HttpResponseMessage> UpdateAsync(
        HttpClient http, int id, string reference, decimal total, uint version) =>
        http.PutAsJsonAsync($"/api/orders/{id}", new UpdateOrderRequest(reference, total, version));

    private static Task<HttpResponseMessage> CancelAsync(HttpClient http, int id, uint version) =>
        http.PostAsJsonAsync($"/api/orders/{id}/cancel", new CancelOrderRequest(version));

    private static async Task AssertConflictAsync(string code, HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = (await response.Content.ReadFromJsonAsync<ProblemDetails>())!;
        Assert.Equal(code, problem.Extensions["code"]?.ToString());
    }

    private async Task<int> CountOrdersAsync()
    {
        using var scope = _api.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<OrdersDbContext>().Orders.CountAsync();
    }
}
