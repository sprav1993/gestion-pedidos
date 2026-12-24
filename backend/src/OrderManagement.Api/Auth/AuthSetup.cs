using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using OrderManagement.Domain.Users;
using OrderManagement.Infrastructure;
using OrderManagement.Infrastructure.Security;

namespace OrderManagement.Api.Auth;

public static class AuthSetup
{
    public const string LoginRateLimit = "login";
    public const string AdminPolicy = "admin";

    public static void AddAuth(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IConfiguration>((options, config) =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = config.GetRequired("Jwt:Issuer"),
                    ValidAudience = config.GetRequired("Jwt:Audience"),
                    IssuerSigningKey = JwtTokenIssuer.CreateSigningKey(config),
                    ValidateIssuerSigningKey = true,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(AdminPolicy, policy => policy.RequireClaim(TokenClaims.Role, UserRole.Admin));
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
}
