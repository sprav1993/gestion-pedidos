using Microsoft.AspNetCore.Identity;
using OrderManagement.Application.Users;
using OrderManagement.Domain.Users;

namespace OrderManagement.Infrastructure.Security;

/// <summary>Usa el hash de ASP.NET Core Identity, que no necesita los datos del usuario.</summary>
public class PasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(null!, password);

    public bool Verify(string passwordHash, string password) =>
        _hasher.VerifyHashedPassword(null!, passwordHash, password) != PasswordVerificationResult.Failed;
}
