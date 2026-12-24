using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OrdersApi.Data;
using OrdersApi.Security;

namespace OrdersApi.Auth;

/// <summary>Emite el token que identifica al usuario en las demás solicitudes.</summary>
public class TokenService(IConfiguration config, TimeProvider clock)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

    public string CreateToken(User user)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimsExtensions.RoleClaim, user.Role)
        };
        if (user.CustomerId is { } customerId)
            claims.Add(new(ClaimsExtensions.CustomerIdClaim, customerId.ToString()));

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = config.GetRequired("Jwt:Issuer"),
            Audience = config.GetRequired("Jwt:Audience"),
            IssuedAt = now,
            NotBefore = now,
            Expires = now.Add(Lifetime),
            Subject = new ClaimsIdentity(claims),
            SigningCredentials = new SigningCredentials(
                AuthSetup.CreateSigningKey(config), SecurityAlgorithms.HmacSha256)
        });
    }
}
