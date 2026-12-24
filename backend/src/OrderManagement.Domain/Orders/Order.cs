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
    public DateTime? UpdatedAt { get; private set; }

    /// <summary>La base la cambia en cada UPDATE. Permite detectar que otra persona modificó el pedido.</summary>
    public uint Version { get; private set; }

    public bool IsPending => Status == OrderStatus.Pending;

    public void Update(string reference, decimal total, DateTime now)
    {
        EnsurePending();
        Reference = reference;
        Total = total;
        UpdatedAt = now;
    }

    public void Cancel(DateTime now) => ChangeStatus(OrderStatus.Cancelled, now);

    public void MarkAsProcessed(DateTime now) => ChangeStatus(OrderStatus.Processed, now);

    private void ChangeStatus(string status, DateTime now)
    {
        EnsurePending();
        Status = status;
        UpdatedAt = now;
    }

    private void EnsurePending()
    {
        if (!IsPending)
            throw new InvalidOperationException("Solo se puede cambiar un pedido pendiente.");
    }
}
