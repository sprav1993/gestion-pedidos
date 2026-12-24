using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OrdersApi.Data;

namespace OrdersApi.Users;

/// <summary>Guarda usuarios nuevos. De la contraseña solo se conserva el hash.</summary>
public class UserRegistrationService(OrdersDbContext db, IPasswordHasher<User> hasher)
{
    /// <returns>false si el nombre de usuario ya existe.</returns>
    public async Task<bool> TryRegisterAsync(User user, string password, CancellationToken ct)
    {
        if (await UsernameExistsAsync(user.Username, ct))
            return false;

        user.PasswordHash = hasher.HashPassword(user, password);
        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException)
        {
            // Otra solicitud simultánea pudo ganar el mismo nombre; si no fue eso, el error se propaga.
            db.ChangeTracker.Clear();
            if (await UsernameExistsAsync(user.Username, ct))
                return false;
            throw;
        }
    }

    private Task<bool> UsernameExistsAsync(string username, CancellationToken ct) =>
        db.Users.AnyAsync(u => u.Username == username, ct);
}
