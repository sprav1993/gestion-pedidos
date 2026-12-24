using System.Security.Cryptography;

namespace OrderManagement.Api;

/// <summary>
/// Agrega usuarios y pedidos ficticios. Está activo en Development y, fuera de ahí, solo si se define
/// Demo:Enabled. El ingreso es el mismo que usa cualquier usuario.
/// </summary>
public static class DemoMode
{
    public static bool IsEnabled(IHostEnvironment environment, IConfiguration config) =>
        environment.IsDevelopment() || config.GetValue<bool>("Demo:Enabled");

    /// <summary>En la demo, si falta la clave JWT, genera una que dura hasta apagar la aplicación.</summary>
    public static void AddDemoMode(this WebApplicationBuilder builder)
    {
        if (IsEnabled(builder.Environment, builder.Configuration)
            && string.IsNullOrEmpty(builder.Configuration["Jwt:Key"]))
            builder.Configuration["Jwt:Key"] = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    }
}
