using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OrdersApi.Data;
using OrdersApi.Security;

namespace OrdersApi.Demo;

/// <summary>
/// Permite probar la solución con datos ficticios. Está activo en Development y, fuera de ahí,
/// solo si se define Demo:Enabled junto con un código de acceso.
/// </summary>
public static class DemoMode
{
    public const string DatabasePathKey = "Demo:DatabasePath";

    private const string AccessCodeKey = "Demo:AccessCode";
    private const string LoginRateLimit = "demo-login";
    private static readonly int[] DemoCustomerIds = [15, 16];

    public static bool IsEnabled(IHostEnvironment environment, IConfiguration config)
    {
        if (environment.IsDevelopment()) return true;
        if (!config.GetValue<bool>("Demo:Enabled")) return false;
        if (config[AccessCodeKey] is not { Length: >= 10 })
            throw new InvalidOperationException($"Fuera de Development, '{AccessCodeKey}' debe tener al menos 10 caracteres.");
        return true;
    }

    /// <summary>Completa la configuración que falte: base SQLite local y clave JWT aleatoria.</summary>
    public static void AddDemoMode(this WebApplicationBuilder builder)
    {
        if (string.IsNullOrEmpty(builder.Configuration["Jwt:Key"]))
            builder.Configuration["Jwt:Key"] = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

        if (string.IsNullOrEmpty(builder.Configuration["ConnectionStrings:Orders"])
            && string.IsNullOrEmpty(builder.Configuration[DatabasePathKey]))
            builder.Configuration[DatabasePathKey] = Path.Combine(builder.Environment.ContentRootPath, "orders-demo.db");

        // Frena los intentos de adivinar el código.
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddFixedWindowLimiter(LoginRateLimit, limiter =>
            {
                limiter.PermitLimit = 20;
                limiter.Window = TimeSpan.FromMinutes(1);
            });
        });
    }

    /// <summary>Crea y llena la base SQLite, y habilita el ingreso de prueba.</summary>
    public static void UseDemoMode(this WebApplication app)
    {
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
            if (db.Database.IsSqlite() && db.Database.EnsureCreated())
                SeedOrders(db);
        }

        app.UseRateLimiter();
        app.MapPost("/api/demo/session", (DemoSessionRequest request, IConfiguration config) =>
        {
            if (!IsValidAccessCode(request.AccessCode, config[AccessCodeKey]))
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            return DemoCustomerIds.Contains(request.CustomerId)
                ? Results.Ok(new { token = CreateToken(request.CustomerId, config) })
                : Results.NotFound();
        }).RequireRateLimiting(LoginRateLimit);
    }

    /// <summary>Compara en tiempo constante. Sin código configurado (solo en Development) deja entrar.</summary>
    private static bool IsValidAccessCode(string? received, string? expected) =>
        string.IsNullOrEmpty(expected) || CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(received ?? "")),
            SHA256.HashData(Encoding.UTF8.GetBytes(expected)));

    private static string CreateToken(int customerId, IConfiguration config) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = config["Jwt:Issuer"],
            Audience = config["Jwt:Audience"],
            Expires = DateTime.UtcNow.AddHours(1),
            Subject = new ClaimsIdentity([new Claim(ClaimsExtensions.CustomerIdClaim, customerId.ToString())]),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!)), SecurityAlgorithms.HmacSha256)
        });

    private static void SeedOrders(OrdersDbContext db)
    {
        var now = DateTime.UtcNow;
        foreach (var (customerId, count) in new[] { (15, 23), (16, 3) })
        {
            db.Orders.AddRange(Enumerable.Range(1, count).Select(n => new Order
            {
                CustomerId = customerId,
                Reference = $"REF-{customerId}{n:000}",
                Total = 35.50m + n * 17.25m,
                Status = OrderStatus.Processed,
                CreatedAt = now.AddHours(-9 * (count - n + 1))
            }));
        }
        db.SaveChanges();
    }

    private record DemoSessionRequest(int CustomerId, string? AccessCode);
}
