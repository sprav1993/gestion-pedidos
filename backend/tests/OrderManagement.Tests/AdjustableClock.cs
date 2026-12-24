namespace OrderManagement.Tests;

/// <summary>Reloj real que las pruebas pueden adelantar.</summary>
public sealed class AdjustableClock : TimeProvider
{
    public TimeSpan Offset { get; set; }

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + Offset;
}
