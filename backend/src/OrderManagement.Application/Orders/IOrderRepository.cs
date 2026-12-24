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

    Task<IReadOnlyList<OrderDto>> ListAsync(
        int customerId, OrderFilter filter, int skip, int take, CancellationToken ct);

    /// <summary>Solo lectura.</summary>
    Task<OrderDetailDto?> GetDetailAsync(int id, int customerId, CancellationToken ct);

    /// <summary>Para modificarlo. No encuentra pedidos de otro cliente.</summary>
    Task<Order?> FindAsync(int id, int customerId, CancellationToken ct);

    /// <summary>Guarda solo si el pedido sigue en la versión que vio el usuario.</summary>
    Task<SaveResult> SaveAsync(Order order, uint expectedVersion, CancellationToken ct);

    Task<IReadOnlyList<Order>> GetPendingAsync(DateTime createdBefore, int limit, CancellationToken ct);

    /// <returns>false si alguno cambió mientras tanto; en ese caso no se guarda ninguno.</returns>
    Task<bool> TrySaveAllAsync(CancellationToken ct);
}

public enum SaveResult { Saved, VersionConflict, DuplicateReference }
