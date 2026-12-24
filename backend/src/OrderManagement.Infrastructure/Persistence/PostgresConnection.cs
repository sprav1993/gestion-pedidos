using Npgsql;

namespace OrderManagement.Infrastructure.Persistence;

public static class PostgresConnection
{
    /// <summary>
    /// Render entrega la conexión como URL (postgresql://usuario:clave@servidor/base) y Npgsql espera
    /// "Host=...;Username=...". Convierte la URL y deja igual lo que ya tiene el formato de Npgsql.
    /// </summary>
    public static string Normalize(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var url) || url.Scheme is not ("postgres" or "postgresql"))
            return value;

        var credentials = url.UserInfo.Split(':', 2);
        return new NpgsqlConnectionStringBuilder
        {
            Host = url.Host,
            Port = url.Port > 0 ? url.Port : NpgsqlConnection.DefaultPort,
            Database = Uri.UnescapeDataString(url.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(credentials[0]),
            Password = Uri.UnescapeDataString(credentials.ElementAtOrDefault(1) ?? "")
        }.ConnectionString;
    }
}
