using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using OrdersApi.Data;
using OrdersApi.Demo;
using OrdersApi.Orders;
using OrdersApi.Security;

var builder = WebApplication.CreateBuilder(args);

var demo = DemoMode.IsEnabled(builder.Environment, builder.Configuration);
if (demo)
    builder.AddDemoMode();

builder.Services.AddDbContext<OrdersDbContext>((services, options) =>
{
    var config = services.GetRequiredService<IConfiguration>();
    if (config[DemoMode.DatabasePathKey] is { } databasePath)
        options.UseSqlite($"Data Source={databasePath}");
    else
        options.UseSqlServer(GetRequired(config, "ConnectionStrings:Orders"));
});

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<OrderRegistrationService>();
builder.Services.AddHostedService<OrderProcessor>();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IConfiguration>((options, config) =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = GetRequired(config, "Jwt:Issuer"),
            ValidAudience = GetRequired(config, "Jwt:Audience"),
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(GetRequired(config, "Jwt:Key"))),
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddSingleton<IAuthorizationHandler, CustomerAccessHandler>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapOrders();
app.MapHealthChecks("/health");

if (demo)
    app.UseDemoMode();

// Al desplegar, la API también entrega el Angular compilado (wwwroot): un solo servicio y sin CORS.
if (Directory.Exists(app.Environment.WebRootPath))
{
    app.UseStaticFiles();
    app.MapFallback("/api/{**path}", () => Results.NotFound());
    app.MapFallbackToFile("index.html");
}

app.Run();

// Los secretos no van en appsettings.json: en desarrollo, user-secrets; en producción, un gestor de secretos.
static string GetRequired(IConfiguration config, string key) =>
    config[key] is { Length: > 0 } value
        ? value
        : throw new InvalidOperationException($"Falta configurar '{key}'.");

public partial class Program;
