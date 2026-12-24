using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrdersApi.Data;

namespace OrdersApi.Orders;

/// <summary>Registra un pedido una sola vez aunque la solicitud se repita.</summary>
public class OrderRegistrationService(OrdersDbContext db, TimeProvider clock)
{
    public async Task<RegistrationResult> RegisterAsync(
        int customerId, string key, string reference, decimal total, CancellationToken ct)
    {
        var hash = ComputeHash(reference, total);

        if (await FindExistingAsync(customerId, key, reference, hash, ct) is { } existing)
            return existing;

        var order = new Order
        {
            CustomerId = customerId,
            Reference = reference,
            Total = total,
            CreatedAt = GetCurrentTime()
        };
        db.IdempotencyKeys.Add(new IdempotencyKey
        {
            CustomerId = customerId,
            Key = key,
            RequestHash = hash,
            Order = order
        });

        try
        {
            // Un solo SaveChanges: pedido y clave se guardan en la misma transacción, o ninguno.
            await db.SaveChangesAsync(ct);
            return new(RegistrationOutcome.Created, CreatedOrderDto.From(order));
        }
        catch (DbUpdateException)
        {
            // Otra solicitud simultánea pudo ganar y activar la restricción UNIQUE.
            // Si es así, su resultado ya está confirmado; si no, el error es otro y se propaga.
            db.ChangeTracker.Clear();
            if (await FindExistingAsync(customerId, key, reference, hash, ct) is { } winner)
                return winner;
            throw;
        }
    }

    private async Task<RegistrationResult?> FindExistingAsync(
        int customerId, string key, string reference, string hash, CancellationToken ct)
    {
        // La referencia se consulta antes que la clave. Al revés, si otra solicitud igual confirma
        // entre ambas consultas, este reintento recibiría un 409 en lugar del pedido original.
        var referenceExists = await db.Orders
            .AnyAsync(o => o.CustomerId == customerId && o.Reference == reference, ct);

        var registration = await db.IdempotencyKeys
            .AsNoTracking()
            .Include(c => c.Order)
            .SingleOrDefaultAsync(c => c.CustomerId == customerId && c.Key == key, ct);

        if (registration is not null)
        {
            return registration.RequestHash == hash
                ? new(RegistrationOutcome.Replayed, CreatedOrderDto.From(registration.Order))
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
