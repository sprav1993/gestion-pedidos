using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Orders;
using OrderManagement.Domain.Orders;

namespace OrderManagement.Infrastructure.Persistence;

public class OrderRepository(OrdersDbContext db) : IOrderRepository
{
    public Task<bool> ReferenceExistsAsync(int customerId, string reference, CancellationToken ct) =>
        db.Orders.AnyAsync(o => o.CustomerId == customerId && o.Reference == reference, ct);

    public Task<IdempotencyKey?> FindKeyAsync(int customerId, string key, CancellationToken ct) =>
        db.IdempotencyKeys
            .AsNoTracking()
            .Include(k => k.Order)
            .SingleOrDefaultAsync(k => k.CustomerId == customerId && k.Key == key, ct);

    public Task<bool> TryAddAsync(IdempotencyKey key, CancellationToken ct)
    {
        // Un solo SaveChanges: pedido y clave se guardan en la misma transacción, o ninguno.
        db.IdempotencyKeys.Add(key);
        return db.TrySaveNewAsync(ct);
    }

    public async Task<IReadOnlyList<OrderDto>> ListAsync(int customerId, int skip, int take, CancellationToken ct) =>
        await db.Orders
            .AsNoTracking()
            .Where(o => o.CustomerId == customerId)
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.Id)
            .Skip(skip)
            .Take(take)
            .Select(o => new OrderDto(o.Id, o.Reference, o.Total, o.Status, o.CreatedAt))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Order>> GetPendingAsync(int limit, CancellationToken ct) =>
        await db.Orders
            .Where(o => o.Status == OrderStatus.Pending)
            .OrderBy(o => o.Id)
            .Take(limit)
            .ToListAsync(ct);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
