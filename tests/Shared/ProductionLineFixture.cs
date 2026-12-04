using Simulador.Engine;
using Simulador.Model;

namespace Simulador.Testing;

// Test and benchmark helper, not product code: a fixed source → queue → processor → sink network
// with a flat snapshot, so line scenarios read compactly. The product uses NetworkRun directly.
// Linked into Simulador.Engine.Tests and Simulador.Benchmarks.

internal sealed record SinkDefinition;

internal sealed record ProductionLineDefinition(
    SourceDefinition Source,
    QueueDefinition Queue,
    ProcessorDefinition Processor,
    SinkDefinition Sink)
{
    internal NetworkDefinition ToNetwork()
    {
        ArgumentNullException.ThrowIfNull(Source);
        ArgumentNullException.ThrowIfNull(Queue);
        ArgumentNullException.ThrowIfNull(Processor);
        ArgumentNullException.ThrowIfNull(Sink);
        return new NetworkDefinition(
            new SourceNodeDefinition("source", Source, RoutingDefinition.To("queue")),
            new QueueNodeDefinition("queue", Queue, RoutingDefinition.To("processor")),
            new ProcessorNodeDefinition("processor", Processor, RoutingDefinition.To("sink")),
            new SinkNodeDefinition("sink"));
    }
}

internal sealed class ProductionLineRun
{
    private readonly NetworkRun _network;

    internal ProductionLineRun(ProductionLineDefinition definition, SimulationOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(definition);
        _network = new NetworkRun(definition.ToNetwork(), options: options);
    }

    internal double Now => _network.Now;
    internal int PendingEventCount => _network.PendingEventCount;
    internal bool IsFaulted => _network.IsFaulted;
    internal bool Step(CancellationToken cancellationToken = default) => _network.Step(cancellationToken);
    internal long RunUntil(double horizon, CancellationToken cancellationToken = default) => _network.RunUntil(horizon, cancellationToken);

    internal ProductionLineSnapshot GetSnapshot()
    {
        var source = _network.GetNodeSnapshot("source");
        var queue = _network.GetNodeSnapshot("queue");
        var machine = _network.GetNodeSnapshot("processor");
        var sink = _network.GetNodeSnapshot("sink");
        var statistics = _network.GetStatistics();
        return new ProductionLineSnapshot(Now, _network.CreatedCount, _network.CompletedCount,
            queue.Content, machine.Content, machine.CurrentEntityId, sink.LastReceivedEntityId,
            sink.MeanWaitingTime, sink.MeanTimeInSystem, machine.BusyTime, machine.Utilization)
        {
            SourceHeldCount = source.Content,
            MeanWaitingCount = queue.MeanContent,
            MaxWaitingCount = queue.MaxContent,
            MeanWorkInProcess = statistics.MeanWorkInProcess,
            MaxWorkInProcess = statistics.MaxWorkInProcess,
            Throughput = statistics.Throughput,
            IdleTime = machine.IdleTime,
            QueueEmptyTime = queue.EmptyTime,
            QueueFullTime = queue.FullTime,
            SourceBlockedTime = source.BlockedTime,
            StatisticsAreValid = statistics.IsValid,
            ThroughputOverflowed = statistics.ThroughputOverflowed
        };
    }
}

internal readonly record struct ProductionLineSnapshot(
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
