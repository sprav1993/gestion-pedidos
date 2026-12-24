using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using OrdersApi.Data;
using OrdersApi.Security;

namespace OrdersApi.Auth;

public static class AuthSetup
{
    public const string LoginRateLimit = "login";
    public const string AdminPolicy = "admin";

    public static void AddAuth(this IServiceCollection services)
    {
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddSingleton<TokenService>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IConfiguration>((options, config) =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = config.GetRequired("Jwt:Issuer"),
                    ValidAudience = config.GetRequired("Jwt:Audience"),
                    IssuerSigningKey = CreateSigningKey(config),
                    ValidateIssuerSigningKey = true,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(AdminPolicy, policy => policy.RequireClaim(ClaimsExtensions.RoleClaim, UserRole.Admin));
        services.AddSingleton<IAuthorizationHandler, CustomerAccessHandler>();

        // Frena los intentos de adivinar contraseñas.
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddFixedWindowLimiter(LoginRateLimit, limiter =>
            {
                limiter.PermitLimit = 20;
                limiter.Window = TimeSpan.FromMinutes(1);
            });
        });
    }

    internal static SymmetricSecurityKey CreateSigningKey(IConfiguration config) =>
        new(Encoding.UTF8.GetBytes(config.GetRequired("Jwt:Key")));
}
