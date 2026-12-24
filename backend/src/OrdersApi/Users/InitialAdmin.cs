using Microsoft.EntityFrameworkCore;
using OrdersApi.Data;

namespace OrdersApi.Users;

/// <summary>
/// Alguien debe crear al primer usuario. Si se define Admin:Password y todavía no hay administrador,
/// se registra uno; los demás usuarios se crean desde la aplicación.
/// </summary>
public static class InitialAdmin
{
    private const string Username = "admin";

    public static async Task CreateInitialAdminAsync(this WebApplication app)
    {
        var password = app.Configuration["Admin:Password"];
        if (string.IsNullOrEmpty(password))
            return;

        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        if (await db.Users.AnyAsync(u => u.Role == UserRole.Admin))
            return;

        var registration = scope.ServiceProvider.GetRequiredService<UserRegistrationService>();
        var admin = new User { Username = Username, FullName = "Administrador", Role = UserRole.Admin };
        if (!await registration.TryRegisterAsync(admin, password, CancellationToken.None))
            app.Logger.LogWarning("No se creó el administrador: ya existe un cliente llamado '{Username}'.", Username);
    }
}
