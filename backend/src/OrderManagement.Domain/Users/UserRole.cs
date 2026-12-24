namespace OrderManagement.Domain.Users;

public static class UserRole
{
    /// <summary>Crea usuarios. No tiene pedidos.</summary>
    public const string Admin = "Admin";

    /// <summary>Ve y registra los pedidos de su cliente.</summary>
    public const string Customer = "Customer";
}
