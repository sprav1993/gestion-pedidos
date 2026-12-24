using Microsoft.EntityFrameworkCore;
using OrdersApi.Data;

namespace OrdersApi.Orders;

/// <summary>
/// El BackgroundService es singleton, así que no recibe el DbContext (scoped).
/// Recibe la fábrica de scopes y crea uno nuevo en cada ciclo.
/// </summary>
public class OrderProcessor(IServiceScopeFactory scopes, ILogger<OrderProcessor> logger) : BackgroundService
{
    private const int BatchSize = 100;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await ProcessPendingAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Sin este catch, un fallo puntual detendría toda la aplicación.
                    logger.LogError(ex, "Falló el ciclo de procesamiento; se reintentará en el siguiente.");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Apagado normal de la aplicación.
        }
    }

    public async Task<int> ProcessPendingAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();

        var pendingOrders = await db.Orders
            .Where(o => o.Status == OrderStatus.Pending)
            .OrderBy(o => o.Id)
            .Take(BatchSize)
            .ToListAsync(ct);

        foreach (var order in pendingOrders)
            order.Status = OrderStatus.Processed;

        await db.SaveChangesAsync(ct);
        return pendingOrders.Count;
    }
}
