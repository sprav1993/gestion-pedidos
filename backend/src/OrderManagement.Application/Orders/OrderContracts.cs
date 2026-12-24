using OrderManagement.Domain.Orders;

namespace OrderManagement.Application.Orders;

/// <summary>No incluye el estado, que cambia solo: así un reintento recibe la misma respuesta.</summary>
public record CreatedOrderDto(int Id, string Reference, decimal Total, DateTime CreatedAt)
{
    // Sumar 0.00m fija dos decimales: así 50 y 50.00 se escriben igual en el JSON.
    public static CreatedOrderDto From(Order o) => new(o.Id, o.Reference, o.Total + 0.00m, o.CreatedAt);
}

public record OrderDto(int Id, string Reference, decimal Total, string Status, DateTime CreatedAt);

/// <summary>Version vuelve a la API al editar o anular, para no pisar un cambio que el usuario no vio.</summary>
public record OrderDetailDto(
    int Id, string Reference, decimal Total, string Status, DateTime CreatedAt, DateTime? UpdatedAt, uint Version)
{
    public static OrderDetailDto From(Order o) =>
        new(o.Id, o.Reference, o.Total, o.Status, o.CreatedAt, o.UpdatedAt, o.Version);
}

/// <summary>Un filtro nulo no se aplica.</summary>
public record OrderFilter(string? Status, string? Reference);

/// <summary>HasMore evita contar todas las filas solo para habilitar el botón "siguiente".</summary>
public record OrderPage(IReadOnlyList<OrderDto> Items, bool HasMore);

public enum RegistrationOutcome { Created, Replayed, KeyReusedWithDifferentData, DuplicateReference }

public record RegistrationResult(RegistrationOutcome Outcome, CreatedOrderDto? Order = null);

public enum ChangeOutcome { Saved, NotFound, NotPending, VersionConflict, DuplicateReference }

public record ChangeResult(ChangeOutcome Outcome, OrderDetailDto? Order = null);
