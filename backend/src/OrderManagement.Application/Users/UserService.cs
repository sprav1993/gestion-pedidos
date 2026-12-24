using OrderManagement.Domain.Users;

namespace OrderManagement.Application.Users;

/// <summary>Administra usuarios. De la contraseña solo se conserva el hash.</summary>
public class UserService(IUserRepository users, IPasswordHasher hasher)
{
    public Task<IReadOnlyList<UserDto>> ListAsync(CancellationToken ct) => users.ListAsync(ct);

    /// <summary>Solo crea clientes: no permite pedir otro rol.</summary>
    /// <returns>null si el nombre de usuario ya existe.</returns>
    public async Task<UserDto?> CreateCustomerAsync(
        string username, string fullName, string password, int customerId, CancellationToken ct)
    {
        var user = User.CreateCustomer(username, fullName, customerId);
        return await TryRegisterAsync(user, password, ct) ? UserDto.From(user) : null;
    }

    /// <summary>Alguien debe crear al primer usuario. No hace nada si ya hay un administrador.</summary>
    /// <returns>false si un cliente ya usa ese nombre.</returns>
    public async Task<bool> EnsureAdminAsync(string username, string password, CancellationToken ct) =>
        await users.AdminExistsAsync(ct)
        || await TryRegisterAsync(User.CreateAdmin(username, "Administrador"), password, ct);

    /// <returns>false si el usuario no existe.</returns>
    public async Task<bool> ChangePasswordAsync(int id, string password, CancellationToken ct)
    {
        if (await users.FindByIdAsync(id, ct) is not { } user)
            return false;

        user.SetPasswordHash(hasher.Hash(password));
        await users.SaveChangesAsync(ct);
        return true;
    }

    private async Task<bool> TryRegisterAsync(User user, string password, CancellationToken ct)
    {
        if (await users.FindByUsernameAsync(user.Username, ct) is not null)
            return false;

        user.SetPasswordHash(hasher.Hash(password));
        return await users.TryAddAsync(user, ct);
    }
}
