using Npgsql;
using OrderManagement.Infrastructure.Persistence;

namespace OrderManagement.Tests;

public class PostgresConnectionTests
{
    [Theory]
    [InlineData("postgresql://app:cl%40ve%3A1@servidor/orders", 5432)]
    [InlineData("postgres://app:cl%40ve%3A1@servidor:6543/orders", 6543)]
    public void Normalize_WithUrl_ReturnsNpgsqlFormat(string url, int port)
    {
        var result = new NpgsqlConnectionStringBuilder(PostgresConnection.Normalize(url));

        Assert.Equal(("servidor", port, "orders"), (result.Host, result.Port, result.Database));
        Assert.Equal(("app", "cl@ve:1"), (result.Username, result.Password));
    }

    [Fact]
    public void Normalize_WithNpgsqlFormat_ReturnsSameValue()
    {
        const string connection = "Host=localhost;Database=orders;Username=postgres;Password=postgres";
        Assert.Equal(connection, PostgresConnection.Normalize(connection));
    }
}
