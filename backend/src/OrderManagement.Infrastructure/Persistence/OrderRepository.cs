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
        return db.TrySaveUniqueAsync(ct);
    }

    public async Task<IReadOnlyList<OrderDto>> ListAsync(
        int customerId, OrderFilter filter, int skip, int take, CancellationToken ct)
    {
        var query = db.Orders.AsNoTracking().Where(o => o.CustomerId == customerId);

        // Todavía no se consulta nada: cada Where se suma al mismo SQL.
        if (filter.Status is { } status)
            query = query.Where(o => o.Status == status);
        if (filter.Reference?.ToLowerInvariant() is { } reference)
            query = query.Where(o => o.Reference.ToLower().Contains(reference));

        return await query
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.Id)
            .Skip(skip)
            .Take(take)
            .Select(o => new OrderDto(o.Id, o.Reference, o.Total, o.Status, o.CreatedAt))
            .ToListAsync(ct);
    }

    public Task<OrderDetailDto?> GetDetailAsync(int id, int customerId, CancellationToken ct) =>
        db.Orders
            .AsNoTracking()
            .Where(o => o.Id == id && o.CustomerId == customerId)
            .Select(o => new OrderDetailDto(
                o.Id, o.Reference, o.Total, o.Status, o.CreatedAt, o.UpdatedAt, o.Version))
            .SingleOrDefaultAsync(ct);

    public Task<Order?> FindAsync(int id, int customerId, CancellationToken ct) =>
        db.Orders.SingleOrDefaultAsync(o => o.Id == id && o.CustomerId == customerId, ct);

    public async Task<SaveResult> SaveAsync(Order order, uint expectedVersion, CancellationToken ct)
    {
        // Se compara contra la versión que vio el usuario, no contra la recién leída.
        db.Entry(order).Property(o => o.Version).OriginalValue = expectedVersion;
        try
        {
            return await db.TrySaveUniqueAsync(ct) ? SaveResult.Saved : SaveResult.DuplicateReference;
        }
        catch (DbUpdateConcurrencyException)
        {
            return SaveResult.VersionConflict;
        }
    }

    public async Task<IReadOnlyList<Order>> GetPendingAsync(DateTime createdBefore, int limit, CancellationToken ct) =>
        await db.Orders
            .Where(o => o.Status == OrderStatus.Pending && o.CreatedAt <= createdBefore)
            .OrderBy(o => o.Id)
            .Take(limit)
            .ToListAsync(ct);

    public async Task<bool> TrySaveAllAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}
