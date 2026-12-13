using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Simulador.Application;
using Simulador.Desktop.Controls;
using Simulador.Model;
using Simulador.Engine;

namespace Simulador.Desktop.Rendering;

/// <summary>A built part of the 3D view and the element behind each of its pieces, for selecting with a click.</summary>
public sealed class SceneModel(Model3DGroup model, IReadOnlyDictionary<GeometryModel3D, (int Stride, IReadOnlyList<string?> Owners)> owners)
{
    public Model3DGroup Model { get; } = model;
    internal IReadOnlyDictionary<GeometryModel3D, (int Stride, IReadOnlyList<string?> Owners)> Owners => owners;

    /// <summary>The element of the piece that holds <paramref name="vertex"/> of <paramref name="model"/>; null for none.</summary>
    public string? Owner(GeometryModel3D model, int vertex) =>
        owners.TryGetValue(model, out var entry) && vertex >= 0 && vertex / entry.Stride < entry.Owners.Count ? entry.Owners[vertex / entry.Stride] : null;
}

/// <summary>
/// Turns the scene into WPF 3D: plan (x, y) becomes (x, height, y) with y up. Boxes of the same material go
/// into one mesh (few meshes draw fast), remembering the element of each box. An element with a model in the
/// catalog gets the model, scaled without deforming to its footprint; what sits on it rises or drops with it.
/// </summary>
public sealed partial class SceneModelBuilder(ModelCatalog? catalog = null)
{
    private const int BoxVertices = 24, QuadVertices = 4;
    private static readonly Dictionary<(Color, bool), Material> Paints = [];
    private static readonly Dictionary<FlowNodeKind, Material> Glyphs = [];
    private static readonly object MaterialsLock = new();
    // Per modelled element: the height of the simple shape and how much higher the model's top is.
    private readonly Dictionary<string, (double Top, double Lift)> _lifts = new(StringComparer.Ordinal);
    private readonly HashSet<string> _fleets = new(StringComparer.Ordinal);
    private IReadOnlyList<SceneObject> _lastFixtures = [];
    private SceneModel? _lastFixtureModel;
    private (ModelSlot?, FlowProfile?, bool)[] _lastSlots = [];
    private readonly Dictionary<string, FlowProfile> _profiles = new(StringComparer.Ordinal);

    /// <summary>What the project alone decides. Reuses the meshes when the fixed geometry is identical.</summary>
    public SceneModel Fixtures(SimulationProject project)
    {
        var fixtures = PlantScene.Fixtures(project);
        // Two production roles can share the same simple footprint.
        var slots = project.Network.Nodes.Select(n => (SlotOf(n), n.Profile, n.ValveClosed)).ToArray();
        if (_lastFixtureModel is { } previous && fixtures.SequenceEqual(_lastFixtures) && slots.SequenceEqual(_lastSlots)) return previous;
        _lifts.Clear();
        _fleets.Clear();
        var builder = new Builder();
        var positions = PlantGeometry.CompleteLayout(project).Positions;
        _handlers.Clear();
        _profiles.Clear();
        if (ReferenceEquals(catalog, ModelCatalog.Default))
            foreach (var node in project.Network.Nodes)
                if (node.Profile is { } profile) _profiles[node.Id] = profile;
        if (ReferenceEquals(catalog, ModelCatalog.Default))
            foreach (var node in project.Network.Nodes.OfType<ProcessorNodeDefinition>())
                if (node.IsHandlingStation) _handlers.Add(node.Id, (MachineCatalog.Of(node), positions[node.Id]));
        var blocks = new List<FixtureBlock>();
        if (catalog is not null)
        {
            // Batch by material within a small range. Appending or moving a station only rebuilds its range.
            foreach (var chunk in project.Network.Nodes.Chunk(16))
            {
                var inputs = chunk.Select(node => (node, positions[node.Id])).ToArray();
                var index = blocks.Count;
                var block = index < _blocks.Count && _blocks[index].Matches(inputs)
                    ? _blocks[index] : BuildBlock(inputs);
                blocks.Add(block);
                builder.Include(block.Geometry);
                foreach (var pair in block.Lifts) _lifts.Add(pair.Key, pair.Value);
            }
        }
        _blocks = blocks;
        foreach (var node in project.Network.Nodes)
            if (node is TransporterPoolNodeDefinition) _fleets.Add(node.Id);
        foreach (var item in fixtures)
        {
            if (catalog is not null && ReferenceEquals(catalog, ModelCatalog.Default) && item.Kind == SceneKind.Operator)
                MobileUnit(builder, item);
            else if (item.NodeId is null || !_lifts.ContainsKey(item.NodeId) || item.Kind is SceneKind.Operator or SceneKind.Aisle)
                builder.Add(item, null);
        }
        _lastSlots = slots;
        _lastFixtures = fixtures;
        return _lastFixtureModel = builder.Build();
    }

    private sealed record FixtureBlock((FlowNodeDefinition Node, NodePosition Position)[] Inputs, SceneModel Geometry,
        Dictionary<string, (double Top, double Lift)> Lifts)
    {
        // A new route replaces a node record but leaves the equipment mesh unchanged.
        public bool Matches((FlowNodeDefinition Node, NodePosition Position)[] inputs)
        {
            if (inputs.Length != Inputs.Length) return false;
            for (int i = 0; i < inputs.Length; i++)
            {
                var (a, at) = Inputs[i];
                var (b, next) = inputs[i];
                if (at != next) return false;
                if (ReferenceEquals(a, b)) continue;
                if (a.Id != b.Id || a.GetType() != b.GetType() || MachineCatalog.Of(a) != MachineCatalog.Of(b)
                    || a.ValveClosed != b.ValveClosed || PlantGeometry.Footprint(a) != PlantGeometry.Footprint(b)
                    || PlantScene.Height(a) != PlantScene.Height(b)) return false;
                if (a is StorageNodeDefinition rack && b is StorageNodeDefinition other &&
                    (rack.Storage.Bays != other.Storage.Bays || rack.Storage.Levels != other.Storage.Levels)) return false;
            }
            return true;
        }
    }
    private List<FixtureBlock> _blocks = [];

    private FixtureBlock BuildBlock((FlowNodeDefinition Node, NodePosition Position)[] inputs)
    {
        var builder = new Builder();
        var lifts = new Dictionary<string, (double Top, double Lift)>(StringComparer.Ordinal);
        foreach (var (node, at) in inputs)
        {
            if (catalog is null) continue;
            if (ReferenceEquals(catalog, ModelCatalog.Default) && AddEquipment(builder, node, at) is { } height3D)
            {
                var original = PlantScene.Height(node);
                lifts[node.Id] = (original, height3D - original);
                continue;
            }
            if (SlotOf(node) is not { } slot) continue;
            var (width, depth) = PlantGeometry.Footprint(node);
            double top;
            if (ReferenceEquals(catalog, ModelCatalog.Default) && slot is ModelSlot.Source or ModelSlot.Queue or ModelSlot.Sink or ModelSlot.Machine)
                top = IndustrialStation(builder, slot, node.Id, at, width, depth);
            else if (catalog.For(slot) is not { } placed) continue;
            else if (node is ProcessorNodeDefinition && slot != ModelSlot.Machine)
                top = Station(builder, node.Id, slot, placed, at.X, at.Y, width, depth);
            else if (placed.Repeat)
            {
                var scale = depth / placed.Depth;
                var count = Math.Max(1, (int)Math.Round(width / (placed.Width * scale)));
                var stretch = width / (count * placed.Width);
                for (var i = 0; i < count; i++)
                    builder.Instance(placed, node.Id, Placement(stretch, scale, 0, at.X - width / 2 + (i + 0.5) * width / count, 0, at.Y));
                top = placed.Height * scale;
            }
            else
            {
                var scale = Math.Min(width / placed.Width, depth / placed.Depth);
                builder.Instance(placed, node.Id, Placement(scale, scale, 0, at.X, 0, at.Y));
                top = placed.Height * scale;
            }
            var height = PlantScene.Height(node);
            lifts[node.Id] = (height, top - height);
        }
        return new(inputs, builder.Build(), lifts);
    }

    private double Station(Builder builder, string id, ModelSlot slot, PlacedModel main,
        double x, double y, double width, double depth)
    {
        var colour = slot switch
        {
            ModelSlot.Assembly => Colors.Teal,
            ModelSlot.Split => Colors.OrangeRed,
            ModelSlot.Pack => Colors.Goldenrod,
            ModelSlot.Unpack => Colors.SteelBlue,
            ModelSlot.Parallel => Colors.RoyalBlue,
            ModelSlot.Batch => Colors.DarkViolet,
            ModelSlot.Inspection => Colors.SeaGreen,
            ModelSlot.Sorting => Colors.DeepPink,
            _ => Colors.DarkSlateGray
        };
        var deck = Math.Min(width, depth) * .065;
        builder.Box(Paint(colour), id, x, y, 0, width, depth, deck, 0);
        var top = deck;
        // All offsets and spans are fractions of the station footprint.
        double Part(PlacedModel part, double dx, double dy, double w, double d, double bottom = 0, double turn = 0)
        {
            var scale = Math.Min(width * w / part.Width, depth * d / part.Depth);
            var baseY = deck + bottom;
            builder.Instance(part, id, Placement(scale, scale, turn, x + width * dx, baseY, y + depth * dy));
            var height = bottom + part.Height * scale;
            top = Math.Max(top, deck + height);
            return height;
        }

        switch (slot)
        {
            case ModelSlot.Assembly when catalog?.For(ModelSlot.Split) is { } arm:
                Part(main, -.24, 0, .46, .86);
                Part(arm, .24, 0, .46, .86, turn: 180);
                break;
            case ModelSlot.Split when catalog?.For(ModelSlot.Press) is { } press:
                Part(press, -.20, 0, .56, .87);
                Part(main, .23, -.23, .40, .41);
                Part(main, .23, .23, .40, .41);
                break;
            case ModelSlot.Pack when catalog?.For(ModelSlot.Parcel) is { } parcel:
                Part(main, -.14, 0, .66, .91);
                Part(parcel, .33, -.17, .28, .28);
                Part(parcel, .33, .17, .28, .28);
                break;
            case ModelSlot.Unpack when catalog?.For(ModelSlot.Crane) is { } crane && catalog.For(ModelSlot.Sink) is { } crate:
                Part(crane, -.14, -.08, .69, .80);
                Part(crate, .32, .22, .31, .42);
                break;
            case ModelSlot.Parallel:
                Part(main, -.24, 0, .44, .93);
                Part(main, .24, 0, .44, .93);
                break;
            case ModelSlot.Batch when catalog?.For(ModelSlot.Unpack) is { } hopper:
                var roof = Part(main, 0, 0, .84, .86);
                Part(hopper, 0, 0, .51, .54, roof * .96);
                break;
            case ModelSlot.Stages when catalog?.For(ModelSlot.Press) is { } piston:
                var bed = Part(main, 0, 0, .95, .92);
                for (var i = -1; i <= 1; i++)
                    Part(piston, i * .26, 0, .22, .35, bed * .96);
                break;
            default:
                Part(main, 0, 0, .93, .93);
                break;
        }
        return top;
    }

    internal SceneObject AdjustVolume(SceneObject volume) =>
        volume.NodeId is { } id && _lifts.TryGetValue(id, out var lift)
            ? volume with { Height = volume.Height + lift.Lift } : volume;

    internal void ClearFixtures()
    {
        _handlers.Clear();
        _profiles.Clear();
        _blocks.Clear();
        _lastSlots = [];
        _lastFixtures = [];
        _lastFixtureModel = null;
        _lifts.Clear();
        _fleets.Clear();
    }

    /// <summary>What the run changes: parts, lights, vehicles and operators. Uses the models of the last <see cref="Fixtures"/>.</summary>
    public SceneModel Contents(IReadOnlyList<SceneObject> objects, IReadOnlyDictionary<int, Brush>? partBrushes = null, IReadOnlyList<WorkMotion>? work = null)
    {
        var builder = new Builder();
        var vehicle = catalog?.For(ModelSlot.Vehicle);
        var loads = _handlers.Count == 0 ? null : DrawHandlers(builder, objects, work);
        foreach (var source in objects)
        {
            var item = source;
            if (item.Kind == SceneKind.Part && item.NodeId is { } owner && _profiles.TryGetValue(owner, out var profile))
            {
                if (profile is FlowProfile.Walkway or FlowProfile.People)
                    MobileUnit(builder, item with { Kind = SceneKind.Operator, Z = .08 });
                else
                    builder.Box(Paint(Color.FromRgb(24, 171, 218)), owner, item.X, item.Y,
                        profile == FlowProfile.Valve ? .95 : item.Z, item.Width, item.Depth, item.Height, item.Angle);
                continue;
            }
            if (item.NodeId is { } id && item.Kind is SceneKind.Part or SceneKind.Light && _lifts.TryGetValue(id, out var lift) && item.Z >= lift.Top - 1e-6)
                item = item with { Z = item.Z + lift.Lift };
            if (item is { Kind: SceneKind.Part, NodeId: { } station } && loads != null && loads.TryGetValue(station, out var load))
                item = item with { X = load.X, Y = load.Y, Z = load.Z };
            if (item.Kind == SceneKind.Light && catalog is not null && ReferenceEquals(catalog, ModelCatalog.Default))
                item = item with { Width = .16, Depth = .16, Height = .23 };
            if (vehicle is not null && item.Kind == SceneKind.Vehicle)
            {
                var scale = Math.Min(item.Width / vehicle.Width, item.Depth / vehicle.Depth);
                builder.Instance(vehicle, item.NodeId, Placement(scale, scale, item.Angle, item.X, item.Z, item.Y));
                continue;
            }
            if (vehicle is not null && item.Kind == SceneKind.Part && item.NodeId is { } pool && _fleets.Contains(pool))
                item = item with { Z = item.Z + vehicle.Height * Math.Min(1.2 / vehicle.Width, 0.8 / vehicle.Depth) - PlantScene.VehicleHeight };
            if (catalog is not null && ReferenceEquals(catalog, ModelCatalog.Default) && item.Kind is SceneKind.Vehicle or SceneKind.Operator)
                MobileUnit(builder, item);
            else builder.Add(item, partBrushes);
        }
        return builder.Build();
    }

    internal static Model3DGroup? Route(SimulationProject project, string from, string to)
    {
        var layout = PlantGeometry.CompleteLayout(project).Positions;
        if (!layout.TryGetValue(from, out var a) || !layout.TryGetValue(to, out var b)) return null;
        var builder = new Builder();
        AddArrow(builder, Paint(Color.FromRgb(0, 145, 164), true), a, b);
        return builder.Build().Model;
    }

    internal static Model3DGroup Connections(SimulationProject project)
    {
        var layout = PlantGeometry.CompleteLayout(project).Positions;
        var builder = new Builder();
        var ink = Paint(Color.FromRgb(0, 145, 164), true);
        foreach (var node in project.Network.Nodes)
        {
            if (!layout.TryGetValue(node.Id, out var start)) continue;
            foreach (var route in node.Routing.Routes)
                if (layout.TryGetValue(route.TargetId, out var end)) AddArrow(builder, ink, start, end);
        }
        return builder.Build().Model;
    }

    private static void AddArrow(Builder builder, Material ink, NodePosition a, NodePosition b)
    {
        var d = new Vector(b.X - a.X, b.Y - a.Y);
        var length = d.Length;
        if (length < .01) return;
        var angle = Math.Atan2(d.Y, d.X) * 180 / Math.PI;
        builder.Box(ink, null, a.X + d.X / 2, a.Y + d.Y / 2, .025, length, .105, .045, angle);
        var wing = Math.Min(.48, length / 8);
        foreach (var side in new[] { -1, 1 })
        {
            var turn = angle + 35 * side;
            var radians = turn * Math.PI / 180;
            builder.Box(ink, null, a.X + d.X * .6 - Math.Cos(radians) * wing / 2,
                a.Y + d.Y * .6 - Math.Sin(radians) * wing / 2, .06, wing, .14, .06, turn);
        }
    }

    /// <summary>A turquoise outline around the selected footprint.</summary>
    public static Model3DGroup Selection(SceneObject volume)
    {
        var builder = new Builder();
        var border = Paint(ScenePalette.Selection, glowing: true);
        var (sin, cos) = Math.SinCos(volume.Angle * Math.PI / 180);
        var w = volume.Width + .2;
        var d = volume.Depth + .2;
        foreach (var side in new[] { -1, 1 })
        {
            builder.Box(border, null, volume.X - side * sin * d / 2, volume.Y + side * cos * d / 2,
                volume.Z + .012, w + .07, .07, .07, volume.Angle);
            builder.Box(border, null, volume.X + side * cos * w / 2, volume.Y + side * sin * w / 2,
                volume.Z + .012, .07, d, .07, volume.Angle);
        }
        return builder.Build().Model;
    }

    /// <summary>The floor: paper with a line every metre and a stronger one every 5 m, as on the plan.</summary>
    public static Model3DGroup Floor(double minX, double minY, double maxX, double maxY)
    {
        var builder = new Builder();
        var (width, depth, centreX, centreY) = (maxX - minX, maxY - minY, (minX + maxX) / 2, (minY + maxY) / 2);
        builder.Ground(Paint(ScenePalette.Paper), centreX, centreY, -.004, width, depth);
        var major = Paint(ScenePalette.MajorGrid);
        var minor = Paint(ScenePalette.MinorGrid);
        int step = width <= 400 && depth <= 400 ? 1 : 5;
        for (var x = Math.Ceiling(minX / step) * step; x <= maxX + 1e-9; x += step)
        {
            bool bold = x % 5 == 0;
            builder.Ground(bold ? major : minor, x, centreY, bold ? -.0015 : -.002, bold ? .08 : .04, depth);
        }
        for (var y = Math.Ceiling(minY / step) * step; y <= maxY + 1e-9; y += step)
        {
            bool bold = y % 5 == 0;
            builder.Ground(bold ? major : minor, centreX, y, bold ? -.0015 : -.002, width, bold ? .08 : .04);
        }
        return builder.Build().Model;
    }

    private static ModelSlot? SlotOf(FlowNodeDefinition node) => node switch
    {
        SourceNodeDefinition => ModelSlot.Source,
        QueueNodeDefinition => ModelSlot.Queue,
        ProcessorNodeDefinition machine => MachineCatalog.Of(machine) switch
        {
            MachinePreset.Assembly => ModelSlot.Assembly,
            MachinePreset.Split => ModelSlot.Split,
            MachinePreset.Pack => ModelSlot.Pack,
            MachinePreset.Unpack => ModelSlot.Unpack,
            MachinePreset.Parallel => ModelSlot.Parallel,
            MachinePreset.Batch => ModelSlot.Batch,
            MachinePreset.Inspection => ModelSlot.Inspection,
            MachinePreset.Sorting => ModelSlot.Sorting,
            MachinePreset.Stages => ModelSlot.Stages,
            MachinePreset.Robot => ModelSlot.Robot,
            MachinePreset.Crane => ModelSlot.Crane,
            MachinePreset.Elevator => ModelSlot.Elevator,
            _ => ModelSlot.Machine
        },
        SinkNodeDefinition => ModelSlot.Sink,
        ConveyorNodeDefinition => ModelSlot.Conveyor,
        _ => null
    };

    /// <summary>Scale, then turn by the plan angle (from x towards y), then move to the plan point at that height.</summary>
    private static Transform3D Placement(double scaleX, double scale, double angle, double x, double height, double y)
    {
        var placement = new Transform3DGroup();
        placement.Children.Add(new ScaleTransform3D(scaleX, scale, scale));
        if (angle != 0) placement.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), -angle)));
        placement.Children.Add(new TranslateTransform3D(x, height, y));
        placement.Freeze();
        return placement;
    }

    private static Material Paint(Color colour, bool glowing = false)
    {
        var key = (colour, glowing);
        lock (MaterialsLock)
        {
            if (Paints.TryGetValue(key, out var known)) return known;
            Material material = new DiffuseMaterial(new SolidColorBrush(colour));
            if (glowing)
                material = new MaterialGroup { Children = { material, new EmissiveMaterial(new SolidColorBrush(ScenePalette.Mix(Colors.Black, colour, 0.55))) } };
            material.Freeze();
            return Paints[key] = material;
        }
    }

    /// <summary>The top of a logic block or resource: a white card with the element's symbol, as on the plan.</summary>
    private static Material Glyph(FlowNodeKind kind)
    {
        lock (MaterialsLock)
        {
            if (Glyphs.TryGetValue(kind, out var known)) return known;
            var drawing = new DrawingGroup();
            using (var dc = drawing.Open())
            {
                dc.DrawRoundedRectangle(Brushes.White, null, new Rect(0, 0, 64, 64), 8, 8);
                GraphSurface.DrawGlyph(dc, kind, new Point(32, 32), 44);
            }
            var material = new DiffuseMaterial(new DrawingBrush(drawing) { Stretch = Stretch.Fill });
            material.Freeze();
            return Glyphs[kind] = material;
        }
    }

    private sealed class Builder
    {
        private readonly Dictionary<Material, Batch> _batches = [];
        private readonly List<GeometryModel3D> _instances = [];
        private readonly Dictionary<GeometryModel3D, (int, IReadOnlyList<string?>)> _owners = [];

        private readonly List<Model3DGroup> _groups = [];

        public void Include(SceneModel model)
        {
            _groups.Add(model.Model);
            foreach (var pair in model.Owners) _owners.Add(pair.Key, pair.Value);
        }

        public void Add(SceneObject item, IReadOnlyDictionary<int, Brush>? partBrushes)
        {
            var (x, y, z, w, d, h, angle, owner) = (item.X, item.Y, item.Z, item.Width, item.Depth, item.Height, item.Angle, item.NodeId);
            switch (item.Kind)
            {
                case SceneKind.Body:
                    var band = Math.Min(0.1, h * 0.25);
                    Box(Paint(ScenePalette.Body), owner, x, y, z, w, d, h - band, angle);
                    Box(Paint(ScenePalette.Role(item.Role)), owner, x, y, z + h - band, w, d, band, angle);
                    break;
                case SceneKind.Pad:
                    Box(Paint(item.Role == FlowNodeKind.Waypoint ? ScenePalette.Role(item.Role) : ScenePalette.Painted(item.Role)), owner, x, y, z, w, d, h, angle);
                    break;
                case SceneKind.Token:
                    Box(Paint(ScenePalette.Role(item.Role)), owner, x, y, z, w, d, h, angle);
                    var card = Math.Min(w, d) * 0.8;
                    Top(Glyph(item.Role), owner, x, y, z + h + 0.003, card);
                    break;
                case SceneKind.Belt:
                    Box(Paint(ScenePalette.Belt), owner, x, y, z, w, d, h, angle);
                    break;
                case SceneKind.Leg:
                    Box(Paint(item.Role == FlowNodeKind.Storage ? ScenePalette.Role(FlowNodeKind.Storage) : ScenePalette.Leg), owner, x, y, z, w, d, h, angle);
                    break;
                case SceneKind.Shelf:
                    Box(Paint(ScenePalette.Shelf), owner, x, y, z, w, d, h, angle);
                    break;
                case SceneKind.Aisle:
                    Box(Paint(ScenePalette.Aisle), owner, x, y, z, w, d, h, angle);
                    break;
                case SceneKind.Part:
                    var colour = item.Pale ? ScenePalette.Staying
                        : item.PartType is { } type && partBrushes?.GetValueOrDefault(type) is SolidColorBrush brush ? brush.Color : ScenePalette.Item;
                    Box(Paint(colour), owner, x, y, z, w, d, h, angle);
                    break;
                case SceneKind.Vehicle:
                    Box(Paint(ScenePalette.Role(FlowNodeKind.Transporters)), owner, x, y, z, w, d, h, angle);
                    break;
                case SceneKind.Operator:
                    // A body in the operators' colour and a white helmet.
                    const double head = 0.26;
                    Box(Paint(ScenePalette.Role(FlowNodeKind.Operators)), owner, x, y, z, w, d, h - head - 0.02, angle);
                    Box(Paint(ScenePalette.Head), owner, x, y, z + h - head, head, head, head, angle);
                    break;
                case SceneKind.Light:
                    Box(Paint(ScenePalette.Light(item.Light), glowing: true), owner, x, y, z, w, d, h, angle);
                    break;
            }
        }

        /// <summary>A model instance: its own pieces (sharing the model's frozen geometry), so a click finds the element.</summary>
        public void Instance(PlacedModel model, string? owner, Transform3D placement)
        {
            foreach (var piece in model.Pieces)
            {
                var transform = new Transform3DGroup();
                transform.Children.Add(piece.Transform);
                transform.Children.Add(placement);
                var copy = new GeometryModel3D(piece.Geometry, piece.Material) { BackMaterial = piece.BackMaterial, Transform = transform };
                copy.Freeze();
                _instances.Add(copy);
                _owners[copy] = (int.MaxValue, [owner]);
            }
        }

        public void Box(Material material, string? owner, double x, double y, double z, double width, double depth, double height, double angle)
        {
            var batch = BatchOf(material, BoxVertices);
            var (cos, sin) = angle == 0 ? (1d, 0d) : (Math.Cos(angle * Math.PI / 180), Math.Sin(angle * Math.PI / 180));
            Point3D Corner(double along, double across, double up) =>
                new(x + along * cos - across * sin, z + up, y + along * sin + across * cos);
            var (a, c, top) = (width / 2, depth / 2, height);
            var (ax, az) = (new Vector3D(cos, 0, sin), new Vector3D(-sin, 0, cos));
            batch.Quad(Corner(-a, -c, top), Corner(a, -c, top), Corner(a, c, top), Corner(-a, c, top), new Vector3D(0, 1, 0));
            batch.Quad(Corner(-a, -c, 0), Corner(a, -c, 0), Corner(a, c, 0), Corner(-a, c, 0), new Vector3D(0, -1, 0));
            batch.Quad(Corner(a, -c, 0), Corner(a, c, 0), Corner(a, c, top), Corner(a, -c, top), ax);
            batch.Quad(Corner(-a, -c, 0), Corner(-a, c, 0), Corner(-a, c, top), Corner(-a, -c, top), -ax);
            batch.Quad(Corner(-a, c, 0), Corner(a, c, 0), Corner(a, c, top), Corner(-a, c, top), az);
            batch.Quad(Corner(-a, -c, 0), Corner(a, -c, 0), Corner(a, -c, top), Corner(-a, -c, top), -az);
            batch.Owners.Add(owner);
        }

        // The floor is seen only from above. One quad per line avoids five hidden faces.
        public void Ground(Material material, double x, double y, double z, double width, double depth)
        {
            var batch = BatchOf(material, QuadVertices);
            var (a, b) = (width / 2, depth / 2);
            batch.Quad(new(x - a, z, y - b), new(x + a, z, y - b), new(x + a, z, y + b), new(x - a, z, y + b), new(0, 1, 0));
            batch.Owners.Add(null);
        }

        /// <summary>A square facing up, with the whole image of its material on it.</summary>
        public void Top(Material material, string? owner, double x, double y, double z, double size)
        {
            var batch = BatchOf(material, QuadVertices);
            var half = size / 2;
            batch.Quad(new Point3D(x - half, z, y - half), new Point3D(x + half, z, y - half), new Point3D(x + half, z, y + half), new Point3D(x - half, z, y + half),
                new Vector3D(0, 1, 0), [new Point(0, 0), new Point(1, 0), new Point(1, 1), new Point(0, 1)]);
            batch.Owners.Add(owner);
        }

        private Batch BatchOf(Material material, int stride)
        {
            if (!_batches.TryGetValue(material, out var batch)) _batches[material] = batch = new Batch(stride);
            return batch;
        }

        public SceneModel Build()
        {
            var group = new Model3DGroup();
            foreach (var (material, batch) in _batches)
            {
                var model = new GeometryModel3D(batch.Mesh(), material);
                model.Freeze();
                group.Children.Add(model);
                _owners[model] = (batch.Stride, batch.Owners);
            }
            foreach (var instance in _instances) group.Children.Add(instance);
            foreach (var child in _groups) group.Children.Add(child);
            group.Freeze();
            return new SceneModel(group, _owners);
        }
    }

    private sealed class Batch(int stride)
    {
        // Accumulate in plain buffers. WPF collection mutations trigger Freezable notifications.
        private readonly List<Point3D> _positions = [];
        private readonly List<Vector3D> _normals = [];
        private readonly List<Point> _textures = [];
        private readonly List<int> _indices = [];
        public int Stride { get; } = stride;
        public List<string?> Owners { get; } = [];

        /// <summary>Four corners in order around the face; the triangles are wound to face <paramref name="normal"/>.</summary>
        public void Quad(Point3D p0, Point3D p1, Point3D p2, Point3D p3, Vector3D normal, Point[]? texture = null)
        {
            var swap = Vector3D.DotProduct(Vector3D.CrossProduct(p1 - p0, p2 - p0), normal) < 0;
            if (swap) (p1, p3) = (p3, p1);
            var first = _positions.Count;
            _positions.Add(p0); _positions.Add(p1); _positions.Add(p2); _positions.Add(p3);
            for (var i = 0; i < 4; i++) _normals.Add(normal);
            if (texture is not null)
            {
                _textures.Add(texture[0]);
                _textures.Add(texture[swap ? 3 : 1]);
                _textures.Add(texture[2]);
                _textures.Add(texture[swap ? 1 : 3]);
            }
            _indices.Add(first); _indices.Add(first + 1); _indices.Add(first + 2);
            _indices.Add(first); _indices.Add(first + 2); _indices.Add(first + 3);
        }

        public MeshGeometry3D Mesh()
        {
            var mesh = new MeshGeometry3D
            {
                Positions = new Point3DCollection(_positions),
                Normals = new Vector3DCollection(_normals),
                TriangleIndices = new Int32Collection(_indices)
            };
            if (_textures.Count > 0) mesh.TextureCoordinates = new PointCollection(_textures);
            mesh.Freeze();
            return mesh;
        }
    }
}
