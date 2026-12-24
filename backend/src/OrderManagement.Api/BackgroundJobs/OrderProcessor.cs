using OrderManagement.Application.Orders;

namespace OrderManagement.Api.BackgroundJobs;

/// <summary>
/// El BackgroundService es singleton, así que no recibe servicios scoped como OrderService o el DbContext.
/// Recibe la fábrica de scopes y crea uno nuevo en cada ciclo.
/// </summary>
public class OrderProcessor(IServiceScopeFactory scopes, ILogger<OrderProcessor> logger) : BackgroundService
{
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
        return await scope.ServiceProvider.GetRequiredService<OrderService>().ProcessPendingAsync(ct);
    }
}
