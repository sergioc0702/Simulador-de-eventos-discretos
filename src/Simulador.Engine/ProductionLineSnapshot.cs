namespace Simulador.Engine;

public readonly record struct ProductionLineSnapshot(
    double Time,
    long CreatedCount,
    long CompletedCount,
    int WaitingCount,
    int InServiceCount,
    long? CurrentEntityId,
    long? LastCompletedEntityId,
    double MeanCompletedWaitingTime,
    double MeanCompletedTimeInSystem,
    double BusyTime,
    double Utilization)
{
    public int SourceHeldCount { get; init; }
}
