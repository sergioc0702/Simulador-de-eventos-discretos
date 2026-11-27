namespace Simulador.Engine;

public readonly record struct NetworkStatistics(
    double ObservationTime,
    long WorkInProcess,
    long MaxWorkInProcess,
    double MeanWorkInProcess,
    double Throughput,
    double MeanCompletedWaitingTime,
    double MeanCompletedTimeInSystem,
    bool IsValid)
{
    public bool ThroughputOverflowed { get; init; }
}
