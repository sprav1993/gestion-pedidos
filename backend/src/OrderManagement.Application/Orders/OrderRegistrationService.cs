using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using OrderManagement.Domain.Orders;

namespace OrderManagement.Application.Orders;

/// <summary>Registra un pedido una sola vez aunque la solicitud se repita.</summary>
public class OrderRegistrationService(IOrderRepository orders, TimeProvider clock)
{
    public async Task<RegistrationResult> RegisterAsync(
        int customerId, string key, string reference, decimal total, CancellationToken ct)
    {
        reference = reference.Trim();
        var hash = ComputeHash(reference, total);

        if (await FindExistingAsync(customerId, key, reference, hash, ct) is { } existing)
            return existing;

        var order = new Order(customerId, reference, total, GetCurrentTime());
        var added = await orders.TryAddAsync(
            new IdempotencyKey { CustomerId = customerId, Key = key, RequestHash = hash, Order = order }, ct);
        if (added)
            return new(RegistrationOutcome.Created, CreatedOrderDto.From(order));

        // Otra solicitud simultánea ganó y activó la restricción UNIQUE: su resultado ya está confirmado.
        return await FindExistingAsync(customerId, key, reference, hash, ct)
            ?? throw new InvalidOperationException("La base rechazó un duplicado que después no se encontró.");
    }

    private async Task<RegistrationResult?> FindExistingAsync(
        int customerId, string key, string reference, string hash, CancellationToken ct)
    {
        // La referencia se consulta antes que la clave. Al revés, si otra solicitud igual confirma
        // entre ambas consultas, este reintento recibiría un 409 en lugar del pedido original.
        var referenceExists = await orders.ReferenceExistsAsync(customerId, reference, ct);

        if (await orders.FindKeyAsync(customerId, key, ct) is { } registered)
        {
            return registered.RequestHash == hash
                ? new(RegistrationOutcome.Replayed, CreatedOrderDto.From(registered.Order))
                : new(RegistrationOutcome.KeyReusedWithDifferentData);
        }

        return referenceExists ? new(RegistrationOutcome.DuplicateReference) : null;
    }

    /// <summary>PostgreSQL guarda microsegundos. Se recorta aquí para que un reintento devuelva la misma fecha.</summary>
    private DateTime GetCurrentTime()
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
    }

    private static string ComputeHash(string reference, decimal total)
    {
        var content = JsonSerializer.SerializeToUtf8Bytes(
            new[] { reference, total.ToString("F2", CultureInfo.InvariantCulture) });
        return Convert.ToHexString(SHA256.HashData(content));
    }
}
