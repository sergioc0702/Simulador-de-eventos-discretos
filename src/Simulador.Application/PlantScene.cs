using Simulador.Engine;
using Simulador.Model;

namespace Simulador.Application;

/// <summary>What a thing of the 3D scene is; the drawing picks its shape and colour from it.</summary>
public enum SceneKind
{
    /// <summary>A tall body: light grey with a band of its role colour on top (entrances, exits, machines).</summary>
    Body,
    /// <summary>A flat slab in its role colour: queue platforms, group bases and waypoints.</summary>
    Pad,
    /// <summary>A flat token in its role colour with the element's symbol on top: logic blocks and resources.</summary>
    Token,
    /// <summary>The band of a conveyor.</summary>
    Belt,
    /// <summary>Metal posts: conveyor legs and rack uprights.</summary>
    Leg,
    /// <summary>A rack shelf.</summary>
    Shelf,
    /// <summary>A 1 m aisle painted on the floor between two waypoints.</summary>
    Aisle,
    Part,
    Vehicle,
    Operator,
    /// <summary>The state light on top of a machine.</summary>
    Light
}

/// <summary>Colour of a machine's light: what it is doing now.</summary>
public enum MachineLight { Idle, Working, SettingUp, Blocked, Down, OffShift }

/// <summary>
/// A box of the scene in metres: centre (<paramref name="X"/>, <paramref name="Y"/>) on the plan, base at
/// <paramref name="Z"/> above the floor; <paramref name="Width"/> runs along x (or along <see cref="Angle"/>),
/// <paramref name="Depth"/> across. <paramref name="NodeId"/> is the element a click on it selects.
/// </summary>
public readonly record struct SceneObject(SceneKind Kind, string? NodeId, double X, double Y, double Z, double Width, double Depth, double Height)
{
    public FlowNodeKind Role { get; init; }
    /// <summary>Parts: the product type, when known.</summary>
    public int? PartType { get; init; }
    /// <summary>Degrees from the plan's x axis towards its y axis.</summary>
    public double Angle { get; init; }
    public MachineLight Light { get; init; }
    /// <summary>Parts in a store still serving their minimum stay.</summary>
    public bool Pale { get; init; }
    public double Top => Z + Height;
}

/// <summary>The plan area the elements cover, in metres.</summary>
public readonly record struct SceneBounds(double MinX, double MinY, double MaxX, double MaxY)
{
    public double Width => MaxX - MinX;
    public double Depth => MaxY - MinY;
    public double CentreX => (MinX + MaxX) / 2;
    public double CentreY => (MinY + MaxY) / 2;
}

/// <summary>
/// Remembers where each vehicle and walking operator was, so it faces the way it last moved.
/// One per view; clear it when a new run starts.
/// </summary>
public sealed class SceneHeadings
{
    private readonly Dictionary<(bool Vehicle, string Pool, int Index), (PlantPoint At, double Angle)> _last = [];

    public double Observe(bool vehicle, string pool, int index, PlantPoint at)
    {
        var key = (vehicle, pool, index);
        var angle = 0d;
        if (_last.TryGetValue(key, out var last))
        {
            angle = last.Angle;
            var (dx, dy) = (at.X - last.At.X, at.Y - last.At.Y);
            if (dx * dx + dy * dy > 1e-8) angle = Math.Atan2(dy, dx) * 180 / Math.PI;
        }
        _last[key] = (at, angle);
        return angle;
    }

    public void Clear() => _last.Clear();
}

/// <summary>
/// The plant in three dimensions, without any drawing technology: <see cref="Fixtures"/> is what the
/// project alone decides (bodies, belts, racks, bases, aisles) and <see cref="Contents"/> what the run
/// changes (parts, lights, vehicles, operators). Each element stands on its real footprint.
/// </summary>
public static class PlantScene
{
    public const double PartSize = 0.4, BeltTop = 0.8, LevelHeight = 1, OperatorHeight = 1.7, VehicleHeight = 0.45;
    /// <summary>Parts drawn at most per element; the rest are counted but not drawn.</summary>
    public const int MaxPartsShown = 4000;
    // Waiting parts stand 5 cm apart: a queue holds 18 per layer, a block 9.
    private const double Pitch = 0.45, PadHeight = 0.02, TokenHeight = 0.1, PlatformHeight = 0.15, ShelfBase = 0.1, ShelfThickness = 0.05;
    private const double BeltThickness = 0.1, BeltWidth = 0.8, LegSize = 0.06, UprightSize = 0.08, LightSize = 0.3, LightHeight = 0.35;
    private const int MaxOnBlock = 12, MaxOnMachine = 4, MaxOnBase = 6, MaxParked = 4, MaxCargoShown = 3;

    /// <summary>How tall an element stands, without what it holds.</summary>
    public static double Height(FlowNodeDefinition node) => node switch
    {
        SourceNodeDefinition => 1,
        SinkNodeDefinition => 0.6,
        ProcessorNodeDefinition => 1.2,
        QueueNodeDefinition => PlatformHeight,
        ConveyorNodeDefinition => BeltTop,
        StorageNodeDefinition rack => rack.Storage.Levels * LevelHeight,
        WaypointNodeDefinition => 0.03,
        OperatorPoolNodeDefinition or TransporterPoolNodeDefinition => PadHeight,
        _ => TokenHeight
    };

    public static IReadOnlyList<SceneObject> Fixtures(SimulationProject project)
    {
        var scene = new List<SceneObject>();
        var positions = PlantGeometry.CompleteLayout(project).Positions;
        foreach (var node in project.Network.Nodes)
        {
            var at = positions[node.Id];
            var (width, depth) = PlantGeometry.Footprint(node);
            var role = NodeKinds.Of(node);
            SceneObject Box(SceneKind kind, double height) => new(kind, node.Id, at.X, at.Y, 0, width, depth, height) { Role = role };
            switch (node)
            {
                case SourceNodeDefinition or SinkNodeDefinition or ProcessorNodeDefinition:
                    scene.Add(Box(SceneKind.Body, Height(node)));
                    break;
                case ConveyorNodeDefinition belt:
                    AddBelt(scene, node.Id, at, belt.Conveyor.Length);
                    break;
                case StorageNodeDefinition rack:
                    AddRack(scene, node.Id, at, rack.Storage);
                    break;
                case WaypointNodeDefinition:
                    scene.Add(new SceneObject(SceneKind.Pad, node.Id, at.X, at.Y, 0, 0.5, 0.5, Height(node)) { Role = role });
                    break;
                case QueueNodeDefinition or OperatorPoolNodeDefinition or TransporterPoolNodeDefinition:
                    scene.Add(Box(SceneKind.Pad, Height(node)));
                    break;
                default:
                    scene.Add(Box(SceneKind.Token, Height(node)));
                    break;
            }
            if (node is OperatorPoolNodeDefinition { Pool: { WalkSpeed: null } pool }) AddOnBase(scene, node.Id, at, pool.Count);
        }
        AddAisles(scene, project, positions);
        return scene;
    }

    public static IReadOnlyList<SceneObject> Contents(SimulationProject project, NetworkSnapshot? snapshot, PlantMotion? motion, SceneHeadings? headings = null)
    {
        var scene = new List<SceneObject>();
        var positions = PlantGeometry.CompleteLayout(project).Positions;
        var states = snapshot?.Nodes.ToDictionary(state => state.Id, StringComparer.Ordinal) ?? [];
        var belts = motion?.Belts.ToDictionary(belt => belt.NodeId, StringComparer.Ordinal) ?? [];
        var waiting = motion?.Waiting.ToDictionary(line => line.NodeId, line => line.Types, StringComparer.Ordinal) ?? [];
        var storage = motion?.Storage.ToDictionary(rack => rack.NodeId, rack => rack.Occupied, StringComparer.Ordinal) ?? [];
        var cargo = motion?.Cargo.ToDictionary(load => (load.PoolId, load.Vehicle), load => load.Types) ?? [];
        var moving = motion?.Vehicles.Select(vehicle => vehicle.PoolId).ToHashSet(StringComparer.Ordinal) ?? [];
        var walking = motion?.Operators.Select(person => person.PoolId).ToHashSet(StringComparer.Ordinal) ?? [];
        foreach (var node in project.Network.Nodes)
        {
            var at = positions[node.Id];
            var (width, depth) = PlantGeometry.Footprint(node);
            var state = states.TryGetValue(node.Id, out var found) ? found : (NodeSnapshot?)null;
            switch (node)
            {
                case ProcessorNodeDefinition:
                    var top = Height(node);
                    scene.Add(new SceneObject(SceneKind.Light, node.Id, at.X + width / 2 - LightSize, at.Y - depth / 2 + LightSize, top, LightSize, LightSize, LightHeight)
                    {
                        Role = FlowNodeKind.Processor, Light = state is { } machine ? LightOf(machine) : MachineLight.Idle
                    });
                    var working = Math.Min(state?.Content ?? 0, MaxOnMachine);
                    for (var i = 0; i < working; i++)
                        scene.Add(Part(node.Id, at.X + (i - (working - 1) / 2.0) * (PartSize + 0.15), at.Y + 0.2, top, null));
                    break;
                case QueueNodeDefinition { Profile: FlowProfile.Tank, Queue.Capacity: int litres }:
                    if (state is { Content: > 0 } liquid)
                        scene.Add(new SceneObject(SceneKind.Part, node.Id, at.X, at.Y, .15, 1.66, 1.16, 1.65 * liquid.Content / litres));
                    break;
                case QueueNodeDefinition:
                    if (state is { Content: > 0 } line)
                        Stack(scene, node.Id, at, node is QueueNodeDefinition { Queue.StackItems: true } ? Pitch : width, depth, PlatformHeight, Math.Min(line.Content, WaitingMotion.MaxShown), waiting.GetValueOrDefault(node.Id));
                    break;
                case AssignNodeDefinition or WaitNodeDefinition or AcquireNodeDefinition or ReleaseNodeDefinition or SynchronizeNodeDefinition:
                    if (state is { Content: > 0 } held)
                        Stack(scene, node.Id, at, width, depth, TokenHeight, Math.Min(held.Content, MaxOnBlock), waiting.GetValueOrDefault(node.Id));
                    break;
                case ConveyorNodeDefinition belt:
                    if (belts.TryGetValue(node.Id, out var riding)) AddRiding(scene, node.Id, at, belt.Conveyor, riding);
                    else if (state is { Content: > 0 } left) AddPacked(scene, node.Id, at, belt.Conveyor, left.Content);
                    break;
                case StorageNodeDefinition rack:
                    if (state is { Content: > 0 } stored) AddStored(scene, node.Id, at, rack.Storage, stored, storage.GetValueOrDefault(node.Id));
                    break;
                case TransporterPoolNodeDefinition fleet when !moving.Contains(node.Id):
                    var parked = Math.Min(fleet.Fleet.Count, MaxParked);
                    for (var i = 0; i < parked; i++)
                        scene.Add(Vehicle(node.Id, at.X + (i % 2 == 0 ? -0.65 : 0.65), at.Y + (i < 2 ? -0.45 : 0.45), 0));
                    break;
                case OperatorPoolNodeDefinition { Pool: { WalkSpeed: not null } pool } when !walking.Contains(node.Id):
                    AddOnBase(scene, node.Id, at, pool.Count);
                    break;
            }
        }
        if (motion is null) return scene;
        foreach (var vehicle in motion.Vehicles)
        {
            if (!positions.ContainsKey(vehicle.PoolId)) continue;
            var angle = headings?.Observe(true, vehicle.PoolId, vehicle.Vehicle, vehicle.Position) ?? 0;
            var cart = Vehicle(vehicle.PoolId, vehicle.Position.X, vehicle.Position.Y, angle);
            scene.Add(cart);
            var shown = Math.Min(vehicle.Load, MaxCargoShown);
            var types = cargo.GetValueOrDefault((vehicle.PoolId, vehicle.Vehicle));
            var (cos, sin) = (Math.Cos(angle * Math.PI / 180), Math.Sin(angle * Math.PI / 180));
            const double size = 0.34;
            for (var i = 0; i < shown; i++)
            {
                var along = (i - (shown - 1) / 2.0) * (size + 0.04);
                scene.Add(new SceneObject(SceneKind.Part, vehicle.PoolId, cart.X + along * cos, cart.Y + along * sin, cart.Top, size, size, size)
                {
                    PartType = TypeAt(types, i), Angle = angle
                });
            }
        }
        foreach (var person in motion.Operators)
        {
            if (!positions.ContainsKey(person.PoolId)) continue;
            var angle = headings?.Observe(false, person.PoolId, person.Operator, person.Position) ?? 0;
            // Beside where it is, as in the plan: 1,6 m to its left, staggered so several show apart.
            scene.Add(Operator(person.PoolId, person.Position.X - 1.6, person.Position.Y + (person.Operator % 3 - 1) * 0.7, angle));
        }
        return scene;
    }

    /// <summary>The plan area the elements cover; 20 × 12 m from the origin when there are none.</summary>
    public static SceneBounds Bounds(SimulationProject project)
    {
        if (project.Network.Nodes.Count == 0) return new SceneBounds(0, 0, 20, 12);
        var positions = PlantGeometry.CompleteLayout(project).Positions;
        var (minX, minY, maxX, maxY) = (double.MaxValue, double.MaxValue, double.MinValue, double.MinValue);
        foreach (var node in project.Network.Nodes)
        {
            var at = positions[node.Id];
            var (width, depth) = PlantGeometry.Footprint(node);
            minX = Math.Min(minX, at.X - width / 2); maxX = Math.Max(maxX, at.X + width / 2);
            minY = Math.Min(minY, at.Y - depth / 2); maxY = Math.Max(maxY, at.Y + depth / 2);
        }
        return new SceneBounds(minX, minY, maxX, maxY);
    }

    /// <summary>The space an element takes, with room for what it holds on top: the selection is drawn around it.</summary>
    public static SceneObject? Volume(SimulationProject project, string nodeId)
    {
        var node = project.Network.Nodes.FirstOrDefault(item => item.Id == nodeId);
        if (node is null) return null;
        var at = PlantGeometry.CompleteLayout(project).Positions[node.Id];
        var (width, depth) = PlantGeometry.Footprint(node);
        var height = node is OperatorPoolNodeDefinition ? OperatorHeight : Height(node) + PartSize;
        return new SceneObject(SceneKind.Body, node.Id, at.X, at.Y, 0, width, depth, height) { Role = NodeKinds.Of(node) };
    }

    private static MachineLight LightOf(NodeSnapshot state) =>
        state.IsDown ? MachineLight.Down
        : state.IsOffShift && !state.IsProcessing && !state.IsSettingUp ? MachineLight.OffShift
        : state.IsSettingUp ? MachineLight.SettingUp
        : state.IsBlocked || state.IsWaitingTransport ? MachineLight.Blocked
        : state.IsProcessing ? MachineLight.Working
        : MachineLight.Idle;

    private static void AddBelt(List<SceneObject> scene, string id, NodePosition at, double length)
    {
        scene.Add(new SceneObject(SceneKind.Belt, id, at.X, at.Y, BeltTop - BeltThickness, length, BeltWidth, BeltThickness) { Role = FlowNodeKind.Conveyor });
        // Legs in pairs, one pair near each end and the rest evenly between, never more than 2 m apart.
        var stations = Math.Max(2, (int)Math.Ceiling(length / 2) + 1);
        var (first, last) = (at.X - length / 2 + 0.15, at.X + length / 2 - 0.15);
        if (last < first) (first, last) = (at.X, at.X);
        for (var i = 0; i < stations; i++)
        {
            var x = first + (last - first) * i / (stations - 1);
            foreach (var side in (ReadOnlySpan<double>)[-1, 1])
                scene.Add(new SceneObject(SceneKind.Leg, id, x, at.Y + side * (BeltWidth / 2 - 0.1), 0, LegSize, LegSize, BeltTop - BeltThickness) { Role = FlowNodeKind.Conveyor });
        }
    }

    private static void AddRack(List<SceneObject> scene, string id, NodePosition at, StorageDefinition storage)
    {
        var (width, depth) = (storage.Bays * 1.0, 1.2);
        var left = at.X - width / 2;
        var height = storage.Levels * LevelHeight;
        for (var bay = 0; bay <= storage.Bays; bay++)
            foreach (var side in (ReadOnlySpan<double>)[-1, 1])
                scene.Add(new SceneObject(SceneKind.Leg, id, left + bay, at.Y + side * (depth / 2 - UprightSize / 2), 0, UprightSize, UprightSize, height) { Role = FlowNodeKind.Storage });
        for (var level = 0; level < storage.Levels; level++)
            scene.Add(new SceneObject(SceneKind.Shelf, id, at.X, at.Y, ShelfBase + level * LevelHeight, width, depth, ShelfThickness) { Role = FlowNodeKind.Storage });
    }

    /// <summary>Operators of a group standing in a row on its base, facing the front of the plan.</summary>
    private static void AddOnBase(List<SceneObject> scene, string id, NodePosition at, int count)
    {
        var shown = Math.Min(count, MaxOnBase);
        var (width, _) = (3.5, 1.5);
        for (var i = 0; i < shown; i++)
            scene.Add(Operator(id, at.X - width / 2 + (i + 0.5) * width / shown, at.Y, 90));
    }

    /// <summary>One stretch of aisle per pair of joined waypoints, however many routes join them.</summary>
    private static void AddAisles(List<SceneObject> scene, SimulationProject project, IReadOnlyDictionary<string, NodePosition> positions)
    {
        var drawn = new HashSet<(string, string)>();
        foreach (var node in project.Network.Nodes)
        {
            if (node is not WaypointNodeDefinition) continue;
            foreach (var route in node.Routing.Routes)
            {
                if (!positions.TryGetValue(route.TargetId, out var to) || route.TargetId == node.Id) continue;
                var pair = string.CompareOrdinal(node.Id, route.TargetId) < 0 ? (node.Id, route.TargetId) : (route.TargetId, node.Id);
                if (!drawn.Add(pair)) continue;
                var from = positions[node.Id];
                var (dx, dy) = (to.X - from.X, to.Y - from.Y);
                // Half a metre past each waypoint, like the rounded ends of the band on the plan.
                scene.Add(new SceneObject(SceneKind.Aisle, null, (from.X + to.X) / 2, (from.Y + to.Y) / 2, 0, Math.Sqrt(dx * dx + dy * dy) + 1, 1, 0.01)
                {
                    Role = FlowNodeKind.Waypoint, Angle = Math.Atan2(dy, dx) * 180 / Math.PI
                });
            }
        }
    }

    /// <summary>Parts in rows and layers on an area, the front part at the right end of the first row.</summary>
    private static void Stack(List<SceneObject> scene, string id, NodePosition at, double width, double depth, double baseHeight, int count, IReadOnlyList<int>? types)
    {
        var columns = Math.Max(1, (int)((width - 0.1) / Pitch));
        var rows = Math.Max(1, (int)((depth - 0.1) / Pitch));
        for (var i = 0; i < count; i++)
        {
            var (layer, place) = Math.DivRem(i, columns * rows);
            var (row, column) = Math.DivRem(place, columns);
            scene.Add(Part(id, at.X + ((columns - 1) / 2.0 - column) * Pitch, at.Y + (row - (rows - 1) / 2.0) * Pitch,
                baseHeight + layer * PartSize, TypeAt(types, i)));
        }
    }

    /// <summary>Each part on a belt with its front edge at its position from the start.</summary>
    private static void AddRiding(List<SceneObject> scene, string id, NodePosition at, ConveyorDefinition belt, BeltMotion riding)
    {
        var size = Math.Min(PartSize, belt.Spacing * 0.9);
        var (left, right) = (at.X - belt.Length / 2, at.X + belt.Length / 2);
        var shown = Math.Min(riding.Positions.Count, MaxPartsShown);
        for (var i = 0; i < shown; i++)
        {
            var x = left + riding.Positions[i] - size / 2;
            x = right - left <= size ? at.X : Math.Clamp(x, left + size / 2, right - size / 2);
            scene.Add(Part(id, x, at.Y, BeltTop, TypeAt(riding.Types, i), size));
        }
    }

    /// <summary>What a run left on a belt, packed from its end.</summary>
    private static void AddPacked(List<SceneObject> scene, string id, NodePosition at, ConveyorDefinition belt, int content)
    {
        var size = Math.Min(PartSize, belt.Spacing * 0.9);
        var (left, right) = (at.X - belt.Length / 2, at.X + belt.Length / 2);
        var gap = Math.Max(0.05, (belt.Spacing - size) / 2);
        for (var i = 0; i < Math.Min(Math.Min(content, belt.Capacity), MaxPartsShown); i++)
        {
            var x = right - i * belt.Spacing - size / 2 - gap;
            if (x - size / 2 < left) break;
            scene.Add(Part(id, x, at.Y, BeltTop, null, size));
        }
    }

    private static void AddStored(List<SceneObject> scene, string id, NodePosition at, StorageDefinition storage,
        NodeSnapshot state, IReadOnlyList<StorageSlot>? occupied)
    {
        var left = at.X - storage.Bays / 2.0;
        if (occupied is not null)
        {
            foreach (var item in occupied.Take(MaxPartsShown))
                scene.Add(Part(id, left + item.Bay - 0.5, at.Y, ShelfBase + ShelfThickness + (item.Level - 1) * LevelHeight,
                    item.Type) with { Pale = !item.IsReady });
            return;
        }

        var stored = Math.Min(Math.Min(state.Content, storage.Capacity), MaxPartsShown);
        var ready = Math.Min(state.ReadyCount, state.Content);
        for (var i = 0; i < stored; i++)
        {
            var (bay, level) = Math.DivRem(i, storage.Levels);
            scene.Add(Part(id, left + bay + 0.5, at.Y, ShelfBase + ShelfThickness + level * LevelHeight, null) with { Pale = i >= ready });
        }
    }

    private static int? TypeAt(IReadOnlyList<int>? types, int index) => types is not null && index < types.Count ? types[index] : null;

    private static SceneObject Part(string id, double x, double y, double z, int? type, double size = PartSize) =>
        new(SceneKind.Part, id, x, y, z, size, size, size) { PartType = type };

    private static SceneObject Vehicle(string id, double x, double y, double angle) =>
        new(SceneKind.Vehicle, id, x, y, 0, 1.2, 0.8, VehicleHeight) { Role = FlowNodeKind.Transporters, Angle = angle };

    private static SceneObject Operator(string id, double x, double y, double angle) =>
        new(SceneKind.Operator, id, x, y, 0, 0.35, 0.55, OperatorHeight) { Role = FlowNodeKind.Operators, Angle = angle };
}
