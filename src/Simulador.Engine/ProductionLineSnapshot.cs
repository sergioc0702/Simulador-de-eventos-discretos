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
    public double MeanWaitingCount { get; init; }
    public int MaxWaitingCount { get; init; }
    public double MeanWorkInProcess { get; init; }
    public long MaxWorkInProcess { get; init; }
    public double Throughput { get; init; }
    public double IdleTime { get; init; }
    public double QueueEmptyTime { get; init; }
    public double QueueFullTime { get; init; }
    public double SourceBlockedTime { get; init; }
    public bool StatisticsAreValid { get; init; }
    public bool ThroughputOverflowed { get; init; }
}
