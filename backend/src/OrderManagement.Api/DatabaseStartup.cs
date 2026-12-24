using OrderManagement.Application.Users;
using OrderManagement.Infrastructure.Persistence;

namespace OrderManagement.Api;

public static class DatabaseStartup
{
    private const string AdminUsername = "admin";

    /// <summary>Actualiza las tablas y crea los primeros datos: los de la demo y el administrador inicial.</summary>
    public static async Task PrepareDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();

        await database.MigrateAsync();
        if (DemoMode.IsEnabled(app.Environment, app.Configuration))
            await database.LoadDemoDataAsync();

        if (app.Configuration["Admin:Password"] is not { Length: > 0 } password)
            return;

        var users = scope.ServiceProvider.GetRequiredService<UserService>();
        if (!await users.EnsureAdminAsync(AdminUsername, password, CancellationToken.None))
            app.Logger.LogWarning(
                "No se creó el administrador: ya existe un cliente llamado '{Username}'.", AdminUsername);
    }
}
