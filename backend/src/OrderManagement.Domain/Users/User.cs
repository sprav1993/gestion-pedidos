namespace OrderManagement.Domain.Users;

public class User
{
    public const int MaxFullNameLength = 100;

    private User(string username, string fullName, string role, int? customerId)
    {
        Username = NormalizeUsername(username);
        FullName = fullName.Trim();
        Role = role;
        CustomerId = customerId;
    }

    public int Id { get; private set; }

    /// <summary>Se guarda en minúsculas: el ingreso no distingue mayúsculas.</summary>
    public string Username { get; private set; }
    public string FullName { get; private set; }
    public string PasswordHash { get; private set; } = "";
    public string Role { get; private set; }

    /// <summary>Cliente cuyos pedidos puede ver. El administrador no tiene.</summary>
    public int? CustomerId { get; private set; }

    public static User CreateCustomer(string username, string fullName, int customerId) =>
        new(username, fullName, UserRole.Customer, customerId);

    public static User CreateAdmin(string username, string fullName) =>
        new(username, fullName, UserRole.Admin, customerId: null);

    public static string NormalizeUsername(string username) => username.Trim().ToLowerInvariant();

    public void SetPasswordHash(string passwordHash) => PasswordHash = passwordHash;
}
