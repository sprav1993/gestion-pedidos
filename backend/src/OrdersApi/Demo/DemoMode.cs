using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OrdersApi.Data;

namespace OrdersApi.Demo;

/// <summary>
/// Carga usuarios y pedidos ficticios. Está activo en Development y, fuera de ahí, solo si se define
/// Demo:Enabled. El ingreso es el mismo que usa cualquier usuario.
/// </summary>
public static class DemoMode
{
    private static readonly string DataScriptPath = Path.Combine(AppContext.BaseDirectory, "Demo", "demo-data.sql");

    public static bool IsEnabled(IHostEnvironment environment, IConfiguration config) =>
        environment.IsDevelopment() || config.GetValue<bool>("Demo:Enabled");

    /// <summary>Si falta la clave JWT, genera una que dura hasta apagar la aplicación.</summary>
    public static void AddDemoMode(this WebApplicationBuilder builder)
    {
        if (string.IsNullOrEmpty(builder.Configuration["Jwt:Key"]))
            builder.Configuration["Jwt:Key"] = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    }

    /// <summary>Ejecuta demo-data.sql una sola vez: cuando todavía no hay usuarios.</summary>
    public static async Task LoadDemoDataAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        if (await db.Users.AnyAsync())
            return;

        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        var password = app.Configuration.GetRequired("Demo:Password");

        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(DataScriptPath));
        foreach (var user in await db.Users.ToListAsync())
            user.PasswordHash = hasher.HashPassword(user, password);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
