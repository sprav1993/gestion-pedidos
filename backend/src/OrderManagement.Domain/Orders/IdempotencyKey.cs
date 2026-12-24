namespace OrderManagement.Domain.Orders;

/// <summary>Recuerda qué pedido produjo cada clave, para responder igual ante un reintento.</summary>
public class IdempotencyKey
{
    public int CustomerId { get; set; }
    public required string Key { get; set; }
    public required string RequestHash { get; set; }
    public int OrderId { get; set; }
    public required Order Order { get; set; }
}
