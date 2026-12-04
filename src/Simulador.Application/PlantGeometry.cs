using Simulador.Model;

namespace Simulador.Application;

/// <summary>
/// The plant in metres: each element occupies a real footprint centred on its layout position.
/// The editor draws it, and distances between elements are measured from it.
/// </summary>
public static class PlantGeometry
{
    /// <summary>Step of "snap to grid" when moving elements.</summary>
    public const double GridStep = 0.5;
    /// <summary>Versions 2–3 stored the top-left corner of a 152 × 84 px card; 20 px of that drawing are one metre.</summary>
    public const double LegacyPixelsPerMetre = 20, LegacyWidth = 152, LegacyHeight = 84;

    public static (double Width, double Height) Footprint(FlowNodeDefinition node) => node switch
    {
        SourceNodeDefinition => (2, 2),
        QueueNodeDefinition => (3, 1.5),
        ProcessorNodeDefinition => (2.5, 2),
        OperatorPoolNodeDefinition => (3.5, 1.5),
        ConveyorNodeDefinition belt => (belt.Conveyor.Length, 1),
        TransporterPoolNodeDefinition => (3, 2),
        WaypointNodeDefinition => (1, 1),
        // A rack: one metre per bay, 1,2 m deep.
        StorageNodeDefinition rack => (rack.Storage.Bays, 1.2),
        // Logic blocks are small tokens; a resource is drawn like the groups.
        AssignNodeDefinition or WaitNodeDefinition or AcquireNodeDefinition or ReleaseNodeDefinition or SynchronizeNodeDefinition => (1.5, 1.5),
        ResourceNodeDefinition => (3, 1.5),
        _ => (2, 2)
    };

    /// <summary>Transporters and walking operators travel the distances of the plant: there the layout changes the run.</summary>
    public static bool UsesDistances(NetworkDefinition network) => network.Nodes.Any(node =>
        node is TransporterPoolNodeDefinition or OperatorPoolNodeDefinition { Pool.WalkSpeed: not null });

    /// <summary>
    /// With waypoints, the first group that travels and element it serves whose nearest waypoints (lowest
    /// number on ties) are not joined by aisles; null when every trip has a way. The engine applies the
    /// same rule when a run starts.
    /// </summary>
    public static (string Group, string Element)? Unjoined(SimulationProject project)
    {
        var waypoints = project.Network.Nodes.OfType<WaypointNodeDefinition>().ToArray();
        if (waypoints.Length == 0 || !UsesDistances(project.Network)) return null;
        var points = Points(project);
        var index = waypoints.Select((waypoint, i) => (waypoint.Id, i)).ToDictionary(pair => pair.Id, pair => pair.i, StringComparer.Ordinal);
        var area = Enumerable.Range(0, waypoints.Length).ToArray();
        int Area(int i)
        {
            while (area[i] != i) i = area[i] = area[area[i]];
            return i;
        }
        for (var i = 0; i < waypoints.Length; i++)
            foreach (var route in waypoints[i].Routing.Routes)
                if (index.TryGetValue(route.TargetId, out var other)) area[Area(i)] = Area(other);
        int Nearest(string id)
        {
            var point = points[id];
            var nearest = 0;
            for (var i = 1; i < waypoints.Length; i++)
                if (points[waypoints[i].Id].DistanceTo(point) < points[waypoints[nearest].Id].DistanceTo(point)) nearest = i;
            return nearest;
        }
        foreach (var (group, element) in Served(project.Network))
            if (Area(Nearest(group)) != Area(Nearest(element))) return (group, element);
        return null;
    }

    /// <summary>Each group that travels with every element it goes to: transporters and walking operators.</summary>
    private static IEnumerable<(string Group, string Element)> Served(NetworkDefinition network)
    {
        foreach (var node in network.Nodes)
            if (node.Routing.TransporterId is { } fleet)
            {
                yield return (fleet, node.Id);
                foreach (var route in node.Routing.Routes) yield return (fleet, route.TargetId);
            }
        var walking = network.Nodes.OfType<OperatorPoolNodeDefinition>().Where(pool => pool.Pool.WalkSpeed is not null)
            .Select(pool => pool.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var machine in network.Nodes.OfType<ProcessorNodeDefinition>())
            if (machine.Processor.Operators is { } use && walking.Contains(use.PoolId)) yield return (use.PoolId, machine.Id);
    }

    /// <summary>Centre for an element without a stored position: rows of <paramref name="columns"/>, 10 m apart, 8 m between rows.</summary>
    public static NodePosition DefaultPosition(int index, int columns) => new(4 + index % columns * 10, 4 + index / columns * 8);

    /// <summary>The project's positions, with every element that has none placed as the editor places it.</summary>
    public static ProjectLayout CompleteLayout(SimulationProject project)
    {
        var positions = project.Layout?.Positions.ToDictionary() ?? new Dictionary<string, NodePosition>(StringComparer.Ordinal);
        var columns = Math.Max(4, (int)Math.Ceiling(Math.Sqrt(project.Network.Nodes.Count)));
        for (var i = 0; i < project.Network.Nodes.Count; i++)
            positions.TryAdd(project.Network.Nodes[i].Id, DefaultPosition(i, columns));
        return new ProjectLayout(positions);
    }

    /// <summary>Centres of all elements as plant points, for the engine's transport distances.</summary>
    public static IReadOnlyDictionary<string, PlantPoint> Points(SimulationProject project) =>
        CompleteLayout(project).Positions.ToDictionary(pair => pair.Key, pair => new PlantPoint(pair.Value.X, pair.Value.Y), StringComparer.Ordinal);

    public static NodePosition FromLegacyPixels(NodePosition topLeft) => new(
        Math.Round((topLeft.X + LegacyWidth / 2) / LegacyPixelsPerMetre, 9),
        Math.Round((topLeft.Y + LegacyHeight / 2) / LegacyPixelsPerMetre, 9));

    /// <summary>Free distance between two footprints; zero when they touch or overlap.</summary>
    public static double Gap(FlowNodeDefinition first, NodePosition firstCentre, FlowNodeDefinition second, NodePosition secondCentre)
    {
        var (w1, h1) = Footprint(first);
        var (w2, h2) = Footprint(second);
        var dx = Math.Max(0, Math.Abs(firstCentre.X - secondCentre.X) - (w1 + w2) / 2);
        var dy = Math.Max(0, Math.Abs(firstCentre.Y - secondCentre.Y) - (h1 + h2) / 2);
        return Math.Sqrt(dx * dx + dy * dy);
    }

    /// <summary>Nearest multiple of <paramref name="step"/>, never below zero (layout coordinates are nonnegative).</summary>
    public static double Snap(double value, double step = GridStep) => Math.Max(0, Math.Round(value / step, MidpointRounding.AwayFromZero) * step);
}
