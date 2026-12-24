using OrderManagement.Domain.Orders;

namespace OrderManagement.Application.Orders;

public static class OrderValidator
{
    public static Dictionary<string, string[]> Validate(string? reference, decimal total)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(reference) || reference.Trim().Length > Order.MaxReferenceLength)
            errors["reference"] = ["La referencia es obligatoria y admite hasta 50 caracteres."];
        if (total is <= 0 or > Order.MaxTotal || decimal.Round(total, 2) != total)
            errors["total"] = ["El total debe ser mayor que 0, hasta 1 000 000 y con máximo dos decimales."];
        return errors;
    }
}
