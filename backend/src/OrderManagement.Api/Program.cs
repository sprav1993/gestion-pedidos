using OrderManagement.Api;
using OrderManagement.Api.Auth;
using OrderManagement.Api.BackgroundJobs;
using OrderManagement.Api.Orders;
using OrderManagement.Api.Users;
using OrderManagement.Application;
using OrderManagement.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.AddDemoMode();

builder.Services.AddApplication();
builder.Services.AddInfrastructure();
builder.Services.AddAuth();
builder.Services.AddHostedService<OrderProcessor>();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

var app = builder.Build();
await app.PrepareDatabaseAsync();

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
