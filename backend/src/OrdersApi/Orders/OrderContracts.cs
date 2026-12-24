using OrdersApi.Data;

namespace OrdersApi.Orders;

public record CreateOrderRequest(string? Reference, decimal Total);

/// <summary>Solo datos que no cambian, para que un reintento reciba la misma respuesta.</summary>
public record CreatedOrderDto(int Id, string Reference, decimal Total, DateTime CreatedAt)
{
    // Sumar 0.00m fija dos decimales: así 50 y 50.00 se escriben igual en el JSON.
    public static CreatedOrderDto From(Order o) => new(o.Id, o.Reference, o.Total + 0.00m, o.CreatedAt);
}

public record OrderDto(int Id, string Reference, decimal Total, string Status, DateTime CreatedAt);

/// <summary>HasMore evita contar todas las filas solo para habilitar el botón "siguiente".</summary>
public record OrderPage(IReadOnlyList<OrderDto> Items, bool HasMore);

public enum RegistrationOutcome { Created, Replayed, KeyReusedWithDifferentData, DuplicateReference }

public record RegistrationResult(RegistrationOutcome Outcome, CreatedOrderDto? Order = null);
