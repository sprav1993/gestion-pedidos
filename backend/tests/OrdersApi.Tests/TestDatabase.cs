using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace OrdersApi.Tests;

/// <summary>
/// Crea una base vacía por prueba. Usa SQLite para que las pruebas corran sin instalar nada;
/// si existe la variable TEST_SQLSERVER (cadena de conexión), usa ese SQL Server.
/// </summary>
public sealed class TestDatabase : IDisposable
{
    private readonly string _databaseName = $"OrdersTests_{Guid.NewGuid():N}";
    private readonly string? _serverConnectionString = Environment.GetEnvironmentVariable("TEST_SQLSERVER");

    private string FilePath => Path.Combine(Path.GetTempPath(), _databaseName + ".db");

    public void Configure(DbContextOptionsBuilder options)
    {
        if (string.IsNullOrEmpty(_serverConnectionString))
            options.UseSqlite($"Data Source={FilePath};Pooling=False");
        else
            options.UseSqlServer(new SqlConnectionStringBuilder(_serverConnectionString) { InitialCatalog = _databaseName }.ConnectionString);
    }

    public DbContextOptions<T> CreateOptions<T>() where T : DbContext
    {
        var options = new DbContextOptionsBuilder<T>();
        Configure(options);
        return options.Options;
    }

    public void Dispose()
    {
        if (string.IsNullOrEmpty(_serverConnectionString))
        {
            File.Delete(FilePath);
            return;
        }
        using var db = new DbContext(CreateOptions<DbContext>());
        db.Database.EnsureDeleted();
    }
}
