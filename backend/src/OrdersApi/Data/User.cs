namespace OrdersApi.Data;

public class User
{
    public int Id { get; set; }

    /// <summary>Se guarda en minúsculas: el ingreso no distingue mayúsculas.</summary>
    public required string Username { get; set; }
    public required string FullName { get; set; }
    public string PasswordHash { get; set; } = "";

    public string Role { get; set; } = UserRole.Customer;

    /// <summary>Cliente cuyos pedidos puede ver. El administrador no tiene.</summary>
    public int? CustomerId { get; set; }

    public static string NormalizeUsername(string username) => username.Trim().ToLowerInvariant();
}
