namespace OrderManagement.Application;

internal static class TimeProviderExtensions
{
    /// <summary>PostgreSQL guarda microsegundos. Se recorta aquí para devolver siempre la misma fecha que se guardó.</summary>
    public static DateTime GetDatabaseNow(this TimeProvider clock)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
    }
}
