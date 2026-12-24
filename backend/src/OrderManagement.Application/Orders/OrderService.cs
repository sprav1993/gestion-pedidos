namespace OrderManagement.Application.Orders;

public class OrderService(IOrderRepository orders)
{
    private const int BatchSize = 100;

    public async Task<OrderPage> ListAsync(int customerId, int page, int pageSize, CancellationToken ct)
    {
        // Una fila extra indica si hay otra página.
        var items = await orders.ListAsync(customerId, skip: (page - 1) * pageSize, take: pageSize + 1, ct);
        return new([.. items.Take(pageSize)], items.Count > pageSize);
    }

    /// <returns>Cuántos pedidos se procesaron.</returns>
    public async Task<int> ProcessPendingAsync(CancellationToken ct)
    {
        var pendingOrders = await orders.GetPendingAsync(BatchSize, ct);
        foreach (var order in pendingOrders)
            order.MarkAsProcessed();

        await orders.SaveChangesAsync(ct);
        return pendingOrders.Count;
    }
}
