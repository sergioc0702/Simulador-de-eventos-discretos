namespace Simulador.Model;

/// <summary>Immutable definition of a fixed source → FIFO queue → processor → sink line.</summary>
public sealed record ProductionLineDefinition(
    SourceDefinition Source,
    QueueDefinition Queue,
    ProcessorDefinition Processor,
    SinkDefinition Sink)
{
    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(Source);
        ArgumentNullException.ThrowIfNull(Queue);
        ArgumentNullException.ThrowIfNull(Processor);
        ArgumentNullException.ThrowIfNull(Sink);
        ValidateNonnegativeFinite(Source.FirstArrivalTime, nameof(Source.FirstArrivalTime));
        ValidateNonnegativeFinite(Source.ArrivalInterval, nameof(Source.ArrivalInterval));
        ArgumentOutOfRangeException.ThrowIfNegative(Source.Count);
        ValidateNonnegativeFinite(Processor.ProcessingTime, nameof(Processor.ProcessingTime));
    }

    private static void ValidateNonnegativeFinite(double value, string name)
    {
        if (!double.IsFinite(value) || value < 0)
            throw new ArgumentOutOfRangeException(name, value, "Expected finite, nonnegative seconds.");
    }
}

public sealed record SourceDefinition(double FirstArrivalTime, double ArrivalInterval, long Count);
public sealed record QueueDefinition;
public sealed record ProcessorDefinition(double ProcessingTime);
public sealed record SinkDefinition;
