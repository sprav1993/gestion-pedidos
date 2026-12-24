using Microsoft.EntityFrameworkCore;

namespace OrdersApi.Data;

public static class DatabaseMigration
{
    /// <summary>Crea las tablas o aplica los cambios pendientes al arrancar.</summary>
    public static async Task MigrateDatabaseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<OrdersDbContext>().Database.MigrateAsync();
    }
}
