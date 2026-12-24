using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using OrderManagement.Application.Users;

namespace OrderManagement.Infrastructure.Persistence;

/// <summary>Prepara la base al arrancar.</summary>
public class DatabaseInitializer(OrdersDbContext db, IPasswordHasher hasher, IConfiguration config)
{
    private static readonly string DemoScriptPath =
        Path.Combine(AppContext.BaseDirectory, "Persistence", "demo-data.sql");

    /// <summary>Crea las tablas o aplica los cambios pendientes.</summary>
    public Task MigrateAsync() => db.Database.MigrateAsync();

    /// <summary>Ejecuta demo-data.sql una sola vez: cuando todavía no hay usuarios.</summary>
    public async Task LoadDemoDataAsync()
    {
        if (await db.Users.AnyAsync())
            return;

        var password = config.GetRequired("Demo:Password");
        var script = await File.ReadAllTextAsync(DemoScriptPath);

        // Con reintentos activos, EF Core exige repetir la transacción completa y no solo una parte.
        await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlRawAsync(script);
            foreach (var user in await db.Users.ToListAsync())
                user.SetPasswordHash(hasher.Hash(password));
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        });
    }
}
