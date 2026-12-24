using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Application.Auth;
using OrderManagement.Application.Orders;
using OrderManagement.Application.Users;
using OrderManagement.Infrastructure.Persistence;
using OrderManagement.Infrastructure.Security;

namespace OrderManagement.Infrastructure;

public static class DependencyInjection
{
    public static void AddInfrastructure(this IServiceCollection services)
    {
        services.AddDbContext<OrdersDbContext>((provider, options) => options
            .UseNpgsql(
                PostgresConnection.Normalize(
                    provider.GetRequiredService<IConfiguration>().GetRequired("ConnectionStrings:Orders")),
                // Solo ante fallos transitorios, con espera creciente.
                npgsql => npgsql.EnableRetryOnFailure(maxRetryCount: 3))
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<DatabaseInitializer>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();
    }
}
