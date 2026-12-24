using OrdersApi.Data;

namespace OrdersApi.Users;

public record CreateUserRequest(string? Username, string? FullName, string? Password, int? CustomerId);

public record ChangePasswordRequest(string? Password);

/// <summary>Nunca incluye la contraseña ni su hash.</summary>
public record UserDto(int Id, string Username, string FullName, string Role, int? CustomerId)
{
    public static UserDto From(User u) => new(u.Id, u.Username, u.FullName, u.Role, u.CustomerId);
}
