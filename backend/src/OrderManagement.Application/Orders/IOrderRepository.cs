using OrderManagement.Domain.Orders;

namespace OrderManagement.Application.Orders;

/// <summary>Lo que los casos de uso necesitan de la base de datos. Lo implementa Infrastructure.</summary>
public interface IOrderRepository
{
    Task<bool> ReferenceExistsAsync(int customerId, string reference, CancellationToken ct);

    /// <summary>Incluye el pedido que se creó con esa clave.</summary>
    Task<IdempotencyKey?> FindKeyAsync(int customerId, string key, CancellationToken ct);

    /// <summary>Guarda la clave y su pedido en una misma transacción.</summary>
    /// <returns>false si la clave o la referencia ya existen.</returns>
    Task<bool> TryAddAsync(IdempotencyKey key, CancellationToken ct);

    Task<IReadOnlyList<OrderDto>> ListAsync(int customerId, int skip, int take, CancellationToken ct);

    Task<IReadOnlyList<Order>> GetPendingAsync(int limit, CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);
}
