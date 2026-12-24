using Microsoft.Extensions.Configuration;

namespace OrderManagement.Infrastructure;

public static class ConfigurationExtensions
{
    /// <summary>
    /// Los secretos no van en appsettings.json: en desarrollo, user-secrets; en producción, variables de entorno
    /// o un gestor de secretos.
    /// </summary>
    public static string GetRequired(this IConfiguration config, string key) =>
        config[key] is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"Falta configurar '{key}'.");
}
