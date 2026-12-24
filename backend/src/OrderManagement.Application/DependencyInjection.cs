using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Application.Auth;
using OrderManagement.Application.Orders;
using OrderManagement.Application.Users;

namespace OrderManagement.Application;

public static class DependencyInjection
{
    public static void AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<OrderRegistrationService>();
        services.AddScoped<OrderService>();
        services.AddScoped<UserService>();
        services.AddScoped<LoginService>();
    }
}
