using OrderManagement.Domain.Users;

namespace OrderManagement.Application.Auth;

/// <summary>Emite el token que identifica al usuario en las demás solicitudes.</summary>
public interface ITokenIssuer
{
    string CreateToken(User user);
}
