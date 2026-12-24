using Microsoft.EntityFrameworkCore;
using Npgsql;
using OrderManagement.Infrastructure.Persistence;

namespace OrderManagement.Tests;

/// <summary>
/// Crea una base vacía por prueba y la borra al terminar. TEST_POSTGRES indica el servidor;
/// si falta, usa el PostgreSQL local de docker-compose.
/// </summary>
public sealed class TestDatabase : IDisposable
{
    private const string LocalServer = "Host=localhost;Username=postgres;Password=postgres";

    public string ConnectionString { get; } = new NpgsqlConnectionStringBuilder(
        Environment.GetEnvironmentVariable("TEST_POSTGRES") is { Length: > 0 } server ? server : LocalServer)
    {
        Database = $"orders_tests_{Guid.NewGuid():N}",
        Pooling = false
    }.ConnectionString;

    public void Dispose()
    {
        var options = new DbContextOptionsBuilder<OrdersDbContext>().UseNpgsql(ConnectionString).Options;
        using var db = new OrdersDbContext(options);
        db.Database.EnsureDeleted();
    }
}
