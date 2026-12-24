using OrderManagement.Domain.Users;

namespace OrderManagement.Application.Users;

public interface IUserRepository
{
    Task<IReadOnlyList<UserDto>> ListAsync(CancellationToken ct);

    Task<User?> FindByIdAsync(int id, CancellationToken ct);

    Task<User?> FindByUsernameAsync(string username, CancellationToken ct);

    Task<bool> AdminExistsAsync(CancellationToken ct);

    /// <returns>false si el nombre de usuario ya existe.</returns>
    Task<bool> TryAddAsync(User user, CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);
}
