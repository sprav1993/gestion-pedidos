using OrderManagement.Api.Auth;
using OrderManagement.Application.Users;

namespace OrderManagement.Api.Users;

public record CreateUserRequest(string? Username, string? FullName, string? Password, int? CustomerId);

public record ChangePasswordRequest(string? Password);

public static class UserEndpoints
{
    public static void MapUsers(this IEndpointRouteBuilder app)
    {
        var users = app.MapGroup("/api/users").RequireAuthorization(AuthSetup.AdminPolicy);
        users.MapGet("", ListAsync);
        users.MapPost("", CreateAsync);
        users.MapPut("{id:int}/password", ChangePasswordAsync);
    }

    private static async Task<IResult> ListAsync(UserService users, CancellationToken ct) =>
        Results.Ok(await users.ListAsync(ct));

    private static async Task<IResult> CreateAsync(CreateUserRequest request, UserService users, CancellationToken ct)
    {
        var errors = UserValidator.Validate(
            request.Username, request.FullName, request.Password, request.CustomerId);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var user = await users.CreateCustomerAsync(
            request.Username!, request.FullName!, request.Password!, request.CustomerId!.Value, ct);

        return user is null
            ? Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Ese nombre de usuario ya existe.")
            : Results.Created("/api/users", user);
    }

    private static async Task<IResult> ChangePasswordAsync(
        int id, ChangePasswordRequest request, UserService users, CancellationToken ct)
    {
        var errors = UserValidator.ValidatePassword(request.Password);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        return await users.ChangePasswordAsync(id, request.Password!, ct)
            ? Results.NoContent()
            : Results.NotFound();
    }
}
