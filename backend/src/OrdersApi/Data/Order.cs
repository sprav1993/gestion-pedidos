namespace OrdersApi.Data;

public class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public required string Reference { get; set; }
    public decimal Total { get; set; }
    public string Status { get; set; } = OrderStatus.Pending;
    public DateTime CreatedAt { get; set; }
}
