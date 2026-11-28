using Simulador.Model;
using System.Text.Json.Serialization;

namespace Simulador.Infrastructure.Projects;

// Versioned wire types are separate from domain records.
internal sealed class ProjectDocument
{
    public required string Format { get; init; }
    public required int Version { get; init; }
    public required string Name { get; init; }
    public required RunDocument Run { get; init; }
    public required NodeDocument[] Nodes { get; init; }
    public LayoutDocument[]? Layout { get; init; }
}

internal sealed class LayoutDocument
{
    public required string NodeId { get; init; }
    public required double X { get; init; }
    public required double Y { get; init; }
}

internal sealed class RunDocument
{
    public required double Horizon { get; init; }
    public required int Seed { get; init; }
    public required int MaxEventsAtSameTime { get; init; }
    public required int MaxTransfersAtSameTime { get; init; }
}

internal sealed class NodeDocument
{
    public required string Id { get; init; }
    public required FlowNodeKind Kind { get; init; }
    public SourceDocument? Source { get; init; }
    public QueueDocument? Queue { get; init; }
    public ProcessorDocument? Processor { get; init; }
    public RoutingDocument? Routing { get; init; }
}

internal sealed class SourceDocument
{
    public required double FirstArrivalTime { get; init; }
    public required double ArrivalInterval { get; init; }
    public required long Count { get; init; }
    public required int Priority { get; init; }
}

internal sealed class QueueDocument
{
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required int? Capacity { get; init; }
    public required QueueDiscipline Discipline { get; init; }
}

internal sealed class ProcessorDocument
{
    public required double ProcessingTime { get; init; }
}

internal sealed class RoutingDocument
{
    public required RoutingRule Rule { get; init; }
    public required RouteDocument[] Routes { get; init; }
}

internal sealed class RouteDocument
{
    public required string TargetId { get; init; }
    public required double Weight { get; init; }
}
