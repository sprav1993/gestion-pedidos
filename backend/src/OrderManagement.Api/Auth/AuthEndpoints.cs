using OrderManagement.Application.Auth;

namespace OrderManagement.Api.Auth;

public record LoginRequest(string? Username, string? Password);

public static class AuthEndpoints
{
    public static void MapAuth(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/auth/login", LoginAsync).RequireRateLimiting(AuthSetup.LoginRateLimit);

    // Un solo mensaje de error: no dice si falló el usuario o la contraseña.
    private static async Task<IResult> LoginAsync(LoginRequest request, LoginService login, CancellationToken ct) =>
        await login.LoginAsync(request.Username, request.Password, ct) is { } response
            ? Results.Ok(response)
            : Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Usuario o contraseña incorrectos.");
}
