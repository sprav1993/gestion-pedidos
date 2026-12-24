using OrderManagement.Domain.Orders;

namespace OrderManagement.Application.Orders;

/// <summary>Consulta, edita, anula y procesa pedidos. El registro está en OrderRegistrationService.</summary>
public class OrderService(IOrderRepository orders, TimeProvider clock)
{
    /// <summary>Tiempo que tiene el cliente para editar o anular antes de que se procese.</summary>
    public static readonly TimeSpan ChangeWindow = TimeSpan.FromMinutes(5);

    private const int BatchSize = 100;

    public async Task<OrderPage> ListAsync(
        int customerId, OrderFilter filter, int page, int pageSize, CancellationToken ct)
    {
        // Una fila extra indica si hay otra página.
        var items = await orders.ListAsync(
            customerId, filter, skip: (page - 1) * pageSize, take: pageSize + 1, ct);
        return new([.. items.Take(pageSize)], items.Count > pageSize);
    }

    public Task<OrderDetailDto?> GetAsync(int id, int customerId, CancellationToken ct) =>
        orders.GetDetailAsync(id, customerId, ct);

    public Task<ChangeResult> UpdateAsync(
        int id, int customerId, string reference, decimal total, uint version, CancellationToken ct) =>
        ChangeAsync(id, customerId, version, (order, now) => order.Update(reference.Trim(), total, now), ct);

    /// <summary>No borra la fila: el pedido queda como anulado y conserva su historia.</summary>
    public Task<ChangeResult> CancelAsync(int id, int customerId, uint version, CancellationToken ct) =>
        ChangeAsync(id, customerId, version, (order, now) => order.Cancel(now), ct);

    /// <returns>Cuántos pedidos se procesaron.</returns>
    public async Task<int> ProcessPendingAsync(CancellationToken ct)
    {
        var now = clock.GetDatabaseNow();
        var pendingOrders = await orders.GetPendingAsync(createdBefore: now - ChangeWindow, BatchSize, ct);
        foreach (var order in pendingOrders)
            order.MarkAsProcessed(now);

        // Si un cliente cambió uno en este instante, el próximo ciclo los vuelve a leer.
        return await orders.TrySaveAllAsync(ct) ? pendingOrders.Count : 0;
    }

    private async Task<ChangeResult> ChangeAsync(
        int id, int customerId, uint version, Action<Order, DateTime> change, CancellationToken ct)
    {
        if (await orders.FindAsync(id, customerId, ct) is not { } order)
            return new(ChangeOutcome.NotFound);
        if (!order.IsPending)
            return new(ChangeOutcome.NotPending);

        change(order, clock.GetDatabaseNow());

        return await orders.SaveAsync(order, version, ct) switch
        {
            SaveResult.Saved => new(ChangeOutcome.Saved, OrderDetailDto.From(order)),
            SaveResult.DuplicateReference => new(ChangeOutcome.DuplicateReference),
            _ => new(ChangeOutcome.VersionConflict)
        };
    }
}
