using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OrdersApi.Auth;
using OrdersApi.Data;

namespace OrdersApi.Users;

public static partial class UserEndpoints
{
    private const int MinPasswordLength = 6;

    private static readonly string PasswordRule =
        $"La contraseña debe tener entre {MinPasswordLength} y {AuthEndpoints.MaxPasswordLength} caracteres.";

    public static void MapUsers(this IEndpointRouteBuilder app)
    {
        var users = app.MapGroup("/api/users").RequireAuthorization(AuthSetup.AdminPolicy);
        users.MapGet("", ListAsync);
        users.MapPost("", CreateAsync);
        users.MapPut("{id:int}/password", ChangePasswordAsync);
    }

    private static async Task<IResult> ListAsync(OrdersDbContext db, CancellationToken ct) =>
        Results.Ok(await db.Users
            .AsNoTracking()
            .OrderBy(u => u.Username)
            .Select(u => new UserDto(u.Id, u.Username, u.FullName, u.Role, u.CustomerId))
            .ToListAsync(ct));

    private static async Task<IResult> CreateAsync(
        CreateUserRequest request, UserRegistrationService registration, CancellationToken ct)
    {
        var username = User.NormalizeUsername(request.Username ?? "");
        var errors = Validate(username, request);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        // El rol no se recibe: por aquí solo se crean clientes, nunca administradores.
        var user = new User
        {
            Username = username,
            FullName = request.FullName!.Trim(),
            Role = UserRole.Customer,
            CustomerId = request.CustomerId
        };

        return await registration.TryRegisterAsync(user, request.Password!, ct)
            ? Results.Created("/api/users", UserDto.From(user))
            : Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Ese nombre de usuario ya existe.");
    }

    private static async Task<IResult> ChangePasswordAsync(
        int id,
        ChangePasswordRequest request,
        OrdersDbContext db,
        IPasswordHasher<User> hasher,
        CancellationToken ct)
    {
        if (!IsValidPassword(request.Password))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["password"] = [PasswordRule] });

        if (await db.Users.FindAsync([id], ct) is not { } user)
            return Results.NotFound();

        user.PasswordHash = hasher.HashPassword(user, request.Password!);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static bool IsValidPassword(string? password) =>
        password?.Length is >= MinPasswordLength and <= AuthEndpoints.MaxPasswordLength;

    private static Dictionary<string, string[]> Validate(string username, CreateUserRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (!UsernamePattern().IsMatch(username))
            errors["username"] = ["Usa de 3 a 50 letras sin tilde, números, puntos o guiones."];
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length > 100)
            errors["fullName"] = ["El nombre es obligatorio y admite hasta 100 caracteres."];
        if (!IsValidPassword(request.Password))
            errors["password"] = [PasswordRule];
        if (request.CustomerId is null or <= 0)
            errors["customerId"] = ["El número de cliente debe ser mayor que 0."];
        return errors;
    }

    [GeneratedRegex(@"^[a-z0-9._-]{3,50}\z")]
    private static partial Regex UsernamePattern();
}
