namespace OrderManagement.Domain.Orders;

public class Order(int customerId, string reference, decimal total, DateTime createdAt)
{
    public const int MaxReferenceLength = 50;
    public const decimal MaxTotal = 1_000_000;

    public int Id { get; private set; }
    public int CustomerId { get; private set; } = customerId;
    public string Reference { get; private set; } = reference;
    public decimal Total { get; private set; } = total;
    public string Status { get; private set; } = OrderStatus.Pending;
    public DateTime CreatedAt { get; private set; } = createdAt;

    public void MarkAsProcessed() => Status = OrderStatus.Processed;
}
