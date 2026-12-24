using OrderManagement.Application.Users;
using OrderManagement.Domain.Users;

namespace OrderManagement.Application.Auth;

public record LoginResponse(string AccessToken, string Role, int? CustomerId, string FullName);

public class LoginService(IUserRepository users, IPasswordHasher hasher, ITokenIssuer tokens)
{
    /// <returns>null si el usuario o la contraseña no son correctos.</returns>
    public async Task<LoginResponse?> LoginAsync(string? username, string? password, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(username)
            || password is not { Length: > 0 and <= UserValidator.MaxPasswordLength })
            return null;

        var user = await users.FindByUsernameAsync(User.NormalizeUsername(username), ct);
        if (user is null)
        {
            // Mismo trabajo que con un usuario real: el tiempo de respuesta no revela si existe.
            hasher.Hash(password);
            return null;
        }

        return hasher.Verify(user.PasswordHash, password)
            ? new(tokens.CreateToken(user), user.Role, user.CustomerId, user.FullName)
            : null;
    }
}
