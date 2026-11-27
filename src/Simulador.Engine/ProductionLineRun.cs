using Simulador.Model;

namespace Simulador.Engine;

/// <summary>Convenience adapter for a source → queue → processor → sink network.</summary>
public sealed class ProductionLineRun
{
    private readonly NetworkRun _network;

    public ProductionLineRun(ProductionLineDefinition definition, SimulationOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(definition);
        definition.Validate();
        _network = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("source", definition.Source, RoutingDefinition.To("queue")),
            new QueueNodeDefinition("queue", definition.Queue, RoutingDefinition.To("processor")),
            new ProcessorNodeDefinition("processor", definition.Processor, RoutingDefinition.To("sink")),
            new SinkNodeDefinition("sink")), options: options);
    }

    public double Now => _network.Now;
    public int PendingEventCount => _network.PendingEventCount;
    public bool IsFaulted => _network.IsFaulted;
    public bool Step(CancellationToken cancellationToken = default) => _network.Step(cancellationToken);
    public long RunUntil(double horizon, CancellationToken cancellationToken = default) => _network.RunUntil(horizon, cancellationToken);

    public ProductionLineSnapshot GetSnapshot()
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
