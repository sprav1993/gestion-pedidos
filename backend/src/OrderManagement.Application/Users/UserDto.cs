using OrderManagement.Domain.Users;

namespace OrderManagement.Application.Users;

/// <summary>Nunca incluye la contraseña ni su hash.</summary>
public record UserDto(int Id, string Username, string FullName, string Role, int? CustomerId)
{
    public static UserDto From(User u) => new(u.Id, u.Username, u.FullName, u.Role, u.CustomerId);
}
