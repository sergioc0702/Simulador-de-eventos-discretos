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
        Source.Validate();
        Processor.Validate();
        Queue.Validate();
    }

}

internal static class DefinitionValidation
{
    internal static void NonnegativeFinite(double value, string name)
    {
        if (!double.IsFinite(value) || value < 0)
            throw new ArgumentOutOfRangeException(name, value, "Expected finite, nonnegative seconds.");
    }
}

public sealed record SourceDefinition(double FirstArrivalTime, double ArrivalInterval, long Count, int Priority = 0)
{
    internal void Validate()
    {
        DefinitionValidation.NonnegativeFinite(FirstArrivalTime, nameof(FirstArrivalTime));
        DefinitionValidation.NonnegativeFinite(ArrivalInterval, nameof(ArrivalInterval));
        ArgumentOutOfRangeException.ThrowIfNegative(Count);
    }
}
public enum QueueDiscipline { Fifo, Priority }
public sealed record QueueDefinition(int? Capacity = null, QueueDiscipline Discipline = QueueDiscipline.Fifo)
{
    internal void Validate()
    {
        if (Capacity is <= 0) throw new ArgumentOutOfRangeException(nameof(Capacity));
        if (!Enum.IsDefined(Discipline)) throw new ArgumentOutOfRangeException(nameof(Discipline));
    }
}
public sealed record ProcessorDefinition(double ProcessingTime)
{
    internal void Validate() => DefinitionValidation.NonnegativeFinite(ProcessingTime, nameof(ProcessingTime));
}
public sealed record SinkDefinition;
