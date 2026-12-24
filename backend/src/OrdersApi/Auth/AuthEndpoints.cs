using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OrdersApi.Data;

namespace OrdersApi.Auth;

public record LoginRequest(string? Username, string? Password);

public record LoginResponse(string AccessToken, string Role, int? CustomerId, string FullName);

public static class AuthEndpoints
{
    public const int MaxPasswordLength = 128;

    public static void MapAuth(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/auth/login", LoginAsync).RequireRateLimiting(AuthSetup.LoginRateLimit);

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        OrdersDbContext db,
        IPasswordHasher<User> hasher,
        TokenService tokens,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Username)
            || request.Password is not { Length: > 0 and <= MaxPasswordLength })
            return InvalidCredentials();

        var username = User.NormalizeUsername(request.Username);
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Username == username, ct);
        if (user is null)
        {
            // Mismo trabajo que con un usuario real: el tiempo de respuesta no revela si existe.
            hasher.HashPassword(null!, request.Password);
            return InvalidCredentials();
        }

        return hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed
            ? InvalidCredentials()
            : Results.Ok(new LoginResponse(tokens.CreateToken(user), user.Role, user.CustomerId, user.FullName));
    }

    // Un solo mensaje para ambos casos: no dice si falló el usuario o la contraseña.
    private static IResult InvalidCredentials() =>
        Results.Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            title: "Usuario o contraseña incorrectos.");
}
