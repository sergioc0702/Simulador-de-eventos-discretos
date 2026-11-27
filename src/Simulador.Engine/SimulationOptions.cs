namespace Simulador.Engine;

public sealed record SimulationOptions
{
    public int MaxEventsAtSameTime { get; init; } = 1_000_000;
    public int MaxTransfersAtSameTime { get; init; } = 1_000_000;
}
