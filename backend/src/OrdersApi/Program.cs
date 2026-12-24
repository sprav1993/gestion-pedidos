using Microsoft.EntityFrameworkCore;
using OrdersApi;
using OrdersApi.Auth;
using OrdersApi.Data;
using OrdersApi.Demo;
using OrdersApi.Orders;

var builder = WebApplication.CreateBuilder(args);

var demo = DemoMode.IsEnabled(builder.Environment, builder.Configuration);
if (demo)
    builder.AddDemoMode();

builder.Services.AddDbContext<OrdersDbContext>((services, options) =>
{
    var config = services.GetRequiredService<IConfiguration>();
    if (demo && string.IsNullOrEmpty(config["ConnectionStrings:Orders"]))
        options.UseSqlite($"Data Source={config.GetRequired(DemoMode.DatabasePathKey)}");
    else
        options.UseSqlServer(config.GetRequired("ConnectionStrings:Orders"));
});

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<OrderRegistrationService>();
builder.Services.AddHostedService<OrderProcessor>();
builder.Services.AddAuth();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

var app = builder.Build();

if (demo)
    app.SeedDemoData();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapAuth();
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
