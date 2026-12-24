using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OrdersApi.Data;

namespace OrdersApi.Demo;

/// <summary>
/// Prepara una base con usuarios y pedidos ficticios. Está activo en Development y, fuera de ahí,
/// solo si se define Demo:Enabled. El ingreso es el mismo que usaría un usuario real; la contraseña
/// llega por configuración.
/// </summary>
public static class DemoMode
{
    public const string DatabasePathKey = "Demo:DatabasePath";

    private const string PasswordKey = "Demo:Password";

    public static bool IsEnabled(IHostEnvironment environment, IConfiguration config) =>
        environment.IsDevelopment() || config.GetValue<bool>("Demo:Enabled");

    /// <summary>Completa la configuración que falte: base SQLite local y clave JWT aleatoria.</summary>
    public static void AddDemoMode(this WebApplicationBuilder builder)
    {
        if (string.IsNullOrEmpty(builder.Configuration["Jwt:Key"]))
            builder.Configuration["Jwt:Key"] = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

        if (string.IsNullOrEmpty(builder.Configuration[DatabasePathKey]))
            builder.Configuration[DatabasePathKey] = Path.Combine(builder.Environment.ContentRootPath, "orders-demo.db");
    }

    /// <summary>Crea la base SQLite si no existe y registra los usuarios de la demo.</summary>
    public static void SeedDemoData(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

        if (db.Database.IsSqlite() && db.Database.EnsureCreated())
            SeedOrders(db);

        // Dos usuarios, para comprobar que cada uno ve solo sus pedidos.
        var password = app.Configuration.GetRequired(PasswordKey);
        SaveUser("evaluador", "Evaluador", 15);
        SaveUser("cliente", "Cliente de prueba", 16);
        db.SaveChanges();

        void SaveUser(string username, string fullName, int customerId)
        {
            var user = db.Users.SingleOrDefault(u => u.Username == username)
                ?? db.Users.Add(new User { Username = username, FullName = fullName }).Entity;
            user.FullName = fullName;
            user.CustomerId = customerId;
            user.PasswordHash = hasher.HashPassword(user, password);
        }
    }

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
}
