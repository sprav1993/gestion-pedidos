using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OrderManagement.Application.Auth;
using OrderManagement.Domain.Users;

namespace OrderManagement.Infrastructure.Security;

public class JwtTokenIssuer(IConfiguration config, TimeProvider clock) : ITokenIssuer
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

    public string CreateToken(User user)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(TokenClaims.Role, user.Role)
        };
        if (user.CustomerId is { } customerId)
            claims.Add(new(TokenClaims.CustomerId, customerId.ToString()));

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = config.GetRequired("Jwt:Issuer"),
            Audience = config.GetRequired("Jwt:Audience"),
            IssuedAt = now,
            NotBefore = now,
            Expires = now.Add(Lifetime),
            Subject = new ClaimsIdentity(claims),
            SigningCredentials = new SigningCredentials(CreateSigningKey(config), SecurityAlgorithms.HmacSha256)
        });
    }

    /// <summary>La misma clave firma el token y lo valida en cada solicitud.</summary>
    public static SymmetricSecurityKey CreateSigningKey(IConfiguration config) =>
        new(Encoding.UTF8.GetBytes(config.GetRequired("Jwt:Key")));
}
