using System.Collections.Immutable;
using Simulador.Model.Expressions;

namespace Simulador.Model;

public enum FlowProfile { People, Walkway, Water, Tank, Pipe, Valve }
public enum DurationUnit { Seconds, Minutes, Hours, Days }
public enum FlowNodeKind { Source, Queue, Processor, Sink, Operators, Conveyor, Transporters, Waypoint, Storage, Assign, Wait, Acquire, Release, Synchronize, Resource }
public abstract record FlowNodeDefinition(string Id, RoutingDefinition Routing)
{
    public FlowProfile? Profile { get; init; }
    public bool ValveClosed { get; init; }
    public DurationUnit? TimeUnit { get; init; }
    public ImmutableArray<ElementLabel> Labels { get; init; } = [];
    public TriggerDefinition? Triggers { get; init; }
    public PullDefinition? Pull { get; init; }
    public CostDefinition? Cost { get; init; }
}
public sealed record SourceNodeDefinition(string Id, SourceDefinition Source, RoutingDefinition Routing)
    : FlowNodeDefinition(Id, Routing);
public sealed record QueueNodeDefinition(string Id, QueueDefinition Queue, RoutingDefinition Routing)
    : FlowNodeDefinition(Id, Routing);
public enum StationRole { Inspection, Sorting, Robot, Crane, Elevator }
public sealed record ProcessorNodeDefinition(string Id, ProcessorDefinition Processor, RoutingDefinition Routing)
    : FlowNodeDefinition(Id, Routing)
{
    public StationRole? Role { get; init; }
    public bool IsHandlingStation => Role is StationRole.Robot or StationRole.Crane or StationRole.Elevator;
}
/// <summary>A belt of fixed length that moves entities at constant speed and lets them accumulate at its end.</summary>
public sealed record ConveyorNodeDefinition(string Id, ConveyorDefinition Conveyor, RoutingDefinition Routing)
    : FlowNodeDefinition(Id, Routing);
/// <summary>A rack: parts take a slot, stay at least the minimum and leave in the order they became ready.</summary>
public sealed record StorageNodeDefinition(string Id, StorageDefinition Storage, RoutingDefinition Routing)
    : FlowNodeDefinition(Id, Routing);
public sealed record SinkNodeDefinition(string Id) : FlowNodeDefinition(Id, RoutingDefinition.None);
/// <summary>A group of operators that machines borrow; it never holds or routes entities.</summary>
public sealed record OperatorPoolNodeDefinition(string Id, OperatorPoolDefinition Pool) : FlowNodeDefinition(Id, RoutingDefinition.None);
/// <summary>Vehicles that carry entities for the elements that ask for them; it never holds or routes entities itself.</summary>
public sealed record TransporterPoolNodeDefinition(string Id, TransporterPoolDefinition Fleet) : FlowNodeDefinition(Id, RoutingDefinition.None);
/// <summary>
/// A point of the aisles. Its routes are aisle stretches to other waypoints, walkable both ways; it never
/// holds or sends entities. Vehicles and walking operators travel by the aisles when the plant has any.
/// </summary>
public sealed record WaypointNodeDefinition(string Id, RoutingDefinition Routing) : FlowNodeDefinition(Id, Routing);
/// <summary>A point of the plant in metres: the centre of an element.</summary>
public readonly record struct PlantPoint(double X, double Y)
{
    public double DistanceTo(PlantPoint other) => Math.Sqrt((X - other.X) * (X - other.X) + (Y - other.Y) * (Y - other.Y));
}
