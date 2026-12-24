using Microsoft.EntityFrameworkCore;
using OrdersApi;
using OrdersApi.Auth;
using OrdersApi.Data;
using OrdersApi.Demo;
using OrdersApi.Orders;
using OrdersApi.Users;

var builder = WebApplication.CreateBuilder(args);

var demo = DemoMode.IsEnabled(builder.Environment, builder.Configuration);
if (demo)
    builder.AddDemoMode();

builder.Services.AddDbContext<OrdersDbContext>((services, options) => options
    .UseNpgsql(PostgresConnection.Normalize(
        services.GetRequiredService<IConfiguration>().GetRequired("ConnectionStrings:Orders")))
    .UseSnakeCaseNamingConvention());

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<OrderRegistrationService>();
builder.Services.AddScoped<UserRegistrationService>();
builder.Services.AddHostedService<OrderProcessor>();
builder.Services.AddAuth();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

var app = builder.Build();

await app.MigrateDatabaseAsync();
if (demo)
    await app.LoadDemoDataAsync();
await app.CreateInitialAdminAsync();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapAuth();
app.MapUsers();
app.MapOrders();
app.MapHealthChecks("/health");

// Al desplegar, la API también entrega el Angular compilado (wwwroot): un solo servicio y sin CORS.
if (Directory.Exists(app.Environment.WebRootPath))
{
    app.UseStaticFiles();
    app.MapFallback("/api/{**path}", () => Results.NotFound());
    app.MapFallbackToFile("index.html");
}

app.Run();

public partial class Program;
