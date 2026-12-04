using Simulador.Model;

namespace Simulador.Engine.Flow;

/// <summary>A point of the aisles: vehicles and walking operators pass by it; it never holds entities.</summary>
internal sealed class WaypointState(NetworkRun run, WaypointNodeDefinition definition) : NodeState(run, definition, FlowNodeKind.Waypoint)
{
    internal override int Content => 0;
    internal override bool CanReceive => false;
    internal override FlowEntity? Peek() => null;
    protected override void Store(FlowEntity entity) => throw new InvalidOperationException("Waypoints do not hold entities.");
    protected override FlowEntity Remove() => throw new InvalidOperationException("Waypoints do not hold entities.");
}
