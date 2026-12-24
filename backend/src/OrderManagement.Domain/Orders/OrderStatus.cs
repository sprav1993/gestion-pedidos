namespace OrderManagement.Domain.Orders;

public static class OrderStatus
{
    public const string Pending = "Pending";
    public const string Processed = "Processed";
    public const string Cancelled = "Cancelled";

    public static bool IsValid(string status) => status is Pending or Processed or Cancelled;
}
