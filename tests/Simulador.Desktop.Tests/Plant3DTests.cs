using System.IO;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Simulador.Application;
using Simulador.Desktop.Rendering;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class Plant3DTests
{
    private static readonly RoutingDefinition Out = RoutingDefinition.To("salida");

    private static SimulationProject Project(params (FlowNodeDefinition Node, double X, double Y)[] nodes) => new("planta",
        new NetworkDefinition(nodes.Select(pair => pair.Node).ToArray()), new RunSettings(),
        new ProjectLayout(nodes.Select(pair => KeyValuePair.Create(pair.Node.Id, new NodePosition(pair.X, pair.Y)))));

    private static SimulationProject Machine() => Project((new ProcessorNodeDefinition("maquina", new ProcessorDefinition(1), Out), 10, 4));

    private static GeometryModel3D[] Geometries(Model3D model) => model switch
    {
        GeometryModel3D geometry => [geometry],
        Model3DGroup group => group.Children.SelectMany(Geometries).ToArray(),
        _ => []
    };

    private static Color ColorOf(GeometryModel3D model) => ((SolidColorBrush)((DiffuseMaterial)model.Material).Brush).Color;

    private static SceneObject Part(string id, double x) => new(SceneKind.Part, id, x, 5, 0, 0.4, 0.4, 0.4);

    /// <summary>A cube of 1 m from the origin up, as a modelling program would write it.</summary>
    private static string Cube(double width = 1, double height = 1, double depth = 1) => $"""
        v 0 0 0
        v {width} 0 0
        v {width} {height} 0
        v 0 {height} 0
        v 0 0 {depth}
        v {width} 0 {depth}
        v {width} {height} {depth}
        v 0 {height} {depth}
        f 1 2 3 4
        f 5 6 7 8
        f 1 2 6 5
        f 4 3 7 8
        f 1 4 8 5
        f 2 3 7 6
        """.Replace(',', '.');

    private static string Folder(params (string Name, string Text)[] files)
    {
        var folder = Directory.CreateTempSubdirectory("modelos-").FullName;
        foreach (var (name, text) in files) File.WriteAllText(Path.Combine(folder, name), text);
        return folder;
    }

    [Fact]
    public void IndustrialLibrarySpecialistsAndLogicHaveDistinctGeometryEvenWithoutColour()
    {
        var signatures = new HashSet<string>();
        var builder = new SceneModelBuilder(ModelCatalog.Default);
        void Check(FlowNodeKind kind, MachinePreset preset = MachinePreset.Simple)
        {
            var editor = Simulador.Application.Editing.EditorDocument.New();
            var id = editor.AddNode(kind, new NodePosition(10, 10), preset);
            var scene = builder.Fixtures(editor.Current);
            var parts = Geometries(scene.Model);
            Assert.All(parts, p => Assert.Equal(id, scene.Owner(p, 0)));
            var vertices = parts.SelectMany(p => ((MeshGeometry3D)p.Geometry).Positions)
                .Select(p => p.ToString(System.Globalization.CultureInfo.InvariantCulture)).Order().ToArray();
            Assert.True(signatures.Add(string.Join(";", vertices)), $"{kind} {preset}");
            Assert.True(vertices.Length >= 120, $"{kind} {preset}");
        }
        foreach (var preset in Enum.GetValues<MachinePreset>()) Check(MachineCatalog.Kind(preset), preset);
        foreach (var kind in new[] { FlowNodeKind.Assign, FlowNodeKind.Acquire, FlowNodeKind.Release,
            FlowNodeKind.Synchronize, FlowNodeKind.Resource, FlowNodeKind.Wait, FlowNodeKind.Waypoint,
            FlowNodeKind.Storage, FlowNodeKind.Conveyor }) Check(kind);
    }

    [Fact]
    public void IndustrialLibraryCabinetAndRollersKeepOwnersAndCargoHeight()
    {
        var builder = new SceneModelBuilder(ModelCatalog.Default);
        var cabinet = builder.Fixtures(Machine());
        Assert.True(Geometries(cabinet.Model).Length >= 5);
        Assert.All(Geometries(cabinet.Model), part => Assert.Equal("maquina", cabinet.Owner(part, 0)));
        var queue = builder.Fixtures(Project((new QueueNodeDefinition("q", new QueueDefinition(), Out), 4, 5)));
        Assert.True(queue.Model.Bounds.SizeY > .5);
        var load = builder.Contents([Part("q", 4) with { Z = .15 }]);
        Assert.Equal(queue.Model.Bounds.SizeY, load.Model.Bounds.Y, 6);
    }

    [Fact]
    public void A_highlighted_connection_spans_its_endpoints_and_ignores_removed_nodes()
    {
        var project = Project((new ProcessorNodeDefinition("m", new ProcessorDefinition(1), Out), 2, 4),
            (new SinkNodeDefinition("salida"), 10, 4));
        var arrow = SceneModelBuilder.Route(project, "m", "salida");
        Assert.NotNull(arrow);
        Assert.Equal(8, arrow.Bounds.SizeX, 5);
        Assert.Null(SceneModelBuilder.Route(project, "m", "eliminado"));
    }

    [Fact]
    public void A_changed_station_rebuilds_its_silhouette_at_the_same_position()
    {
        var builder = new SceneModelBuilder(ModelCatalog.Default);
        var initial = builder.Fixtures(Machine());
        var parallel = Project((new ProcessorNodeDefinition("maquina", new ProcessorDefinition(1) { Capacity = 2 }, Out), 10, 4));
        var changed = builder.Fixtures(parallel);
        Assert.NotSame(initial, changed);
        Assert.Same(changed, builder.Fixtures(parallel));
        Assert.True(Geometries(changed.Model).Length >= 3);
        Assert.All(Geometries(changed.Model), part => Assert.Equal("maquina", changed.Owner(part, 0)));
    }

    [Fact]
    public void Boxes_of_one_material_share_a_mesh_and_remember_their_element()
    {
        var scene = new SceneModelBuilder().Contents([Part("a", 1), Part("b", 2), Part("c", 3)]);
        var mesh = Assert.Single(Geometries(scene.Model));
        var geometry = (MeshGeometry3D)mesh.Geometry;
        Assert.Equal((72, 108), (geometry.Positions.Count, geometry.TriangleIndices.Count));
        Assert.Equal(("a", "b", "c"), (scene.Owner(mesh, 0), scene.Owner(mesh, 30), scene.Owner(mesh, 71)));
        Assert.True(geometry.IsFrozen);
    }

    [Fact]
    public void Faces_look_outwards()
    {
        var mesh = (MeshGeometry3D)Assert.Single(Geometries(new SceneModelBuilder().Contents([Part("a", 0)]).Model)).Geometry;
        for (var i = 0; i < mesh.TriangleIndices.Count; i += 3)
        {
            var (a, b, c) = (mesh.Positions[mesh.TriangleIndices[i]], mesh.Positions[mesh.TriangleIndices[i + 1]], mesh.Positions[mesh.TriangleIndices[i + 2]]);
            var normal = Vector3D.CrossProduct(b - a, c - a);
            var outwards = new Point3D((a.X + b.X + c.X) / 3, (a.Y + b.Y + c.Y) / 3, (a.Z + b.Z + c.Z) / 3) - new Point3D(0, 0.2, 5);
            Assert.True(Vector3D.DotProduct(normal, outwards) > 0, $"El triángulo {i / 3} mira hacia dentro.");
        }
    }

    [Fact]
    public void A_body_is_grey_with_its_role_colour_on_top_on_its_footprint()
    {
        var scene = new SceneModelBuilder().Fixtures(Machine());
        var parts = Geometries(scene.Model);
        Assert.Equal(2, parts.Length);
        Assert.Contains(parts, part => ColorOf(part) == ScenePalette.Role(FlowNodeKind.Processor));
        Assert.Contains(parts, part => ColorOf(part) == ScenePalette.Body);
        // Plan (x, y) becomes (x, height, y): 2,5 × 2 m around (10, 4), 1,2 m tall.
        Assert.Equal(new Rect3D(8.75, 0, 3, 2.5, 1.2, 2), Rounded(scene.Model.Bounds));
        Assert.All(parts, part => Assert.Equal("maquina", scene.Owner(part, 0)));
    }

    [Theory]
    [InlineData(MachinePreset.Robot)]
    [InlineData(MachinePreset.Crane)]
    [InlineData(MachinePreset.Elevator)]
    public void HandlingMechanismMovesWithSecondStageAndKeepsOwner(MachinePreset preset)
    {
        var editor = Simulador.Application.Editing.EditorDocument.New();
        var id = editor.AddNode(FlowNodeKind.Processor, new(10, 10), preset);
        var builder = new SceneModelBuilder(ModelCatalog.Default);
        builder.Fixtures(editor.Current);
        var start = builder.Contents([], work: [new Simulador.Engine.WorkMotion(id, 0, false) { StageIndex = 1 }]);
        var end = builder.Contents([], work: [new Simulador.Engine.WorkMotion(id, 1, false) { StageIndex = 1 }]);
        Assert.NotEqual(start.Model.Bounds, end.Model.Bounds);
        Assert.All(Geometries(end.Model), mesh => Assert.Equal(id, end.Owner(mesh, 0)));
    }

    [Theory]
    [InlineData(10, 11)]
    [InlineData(500, 101)]
    public void FloorUsesOnlyVisibleFaces(int length, int lines)
    {
        var meshes = Geometries(SceneModelBuilder.Floor(0, 0, length, length))
            .Select(part => Assert.IsType<MeshGeometry3D>(part.Geometry)).ToArray();
        Assert.Equal(4 * (1 + 2 * lines), meshes.Sum(m => m.Positions.Count));
        Assert.All(meshes.SelectMany(m => m.Normals), n => Assert.Equal(new Vector3D(0, 1, 0), n));
    }

    [Fact]
    public void ReconnectingAnEarlierBlockDoesNotRebuildItsMeshesOnTheNextMove()
    {
        var builder = new SceneModelBuilder(ModelCatalog.Default);
        var nodes = Enumerable.Range(0, 24).Select(i =>
            (Node: (FlowNodeDefinition)new ProcessorNodeDefinition($"m{i}", new(1), RoutingDefinition.None), X: 5d * i, Y: 5d)).ToArray();
        var original = builder.Fixtures(Project(nodes));
        var first = Geometries(original.Model).First(g => original.Owner(g, 0) == "m0");
        nodes[0].Node = nodes[0].Node with { Routing = RoutingDefinition.To("m1") };
        nodes[^1].X += 2;
        var edited = builder.Fixtures(Project(nodes));
        Assert.Contains(first, Geometries(edited.Model));
        nodes[0].Node = nodes[0].Node with { Profile = FlowProfile.Valve };
        var valve = builder.Fixtures(Project(nodes));
        Assert.DoesNotContain(first, Geometries(valve.Model));
        Assert.Equal(new SceneModelBuilder(ModelCatalog.Default).Fixtures(Project(nodes)).Model.Bounds, valve.Model.Bounds);
    }

    [Fact]
    public void ReuseUnchangedEquipmentWhileMovingLastMachine()
    {
        var builder = new SceneModelBuilder(ModelCatalog.Default);
        var nodes = Enumerable.Range(0, 40).Select(i =>
            (Node: (FlowNodeDefinition)new ProcessorNodeDefinition($"m{i}", new(1), Out), X: 5d * i, Y: 5d)).ToArray();
        var original = builder.Fixtures(Project(nodes));
        var first = Geometries(original.Model).First(g => original.Owner(g, 0) == "m0");
        nodes[^1].X += 10;
        var moved = builder.Fixtures(Project(nodes));
        Assert.Contains(first, Geometries(moved.Model));
        Assert.Equal("m0", moved.Owner(first, 0));
        Assert.Equal(original.Model.Bounds.SizeX + 10, moved.Model.Bounds.SizeX, 6);
        Assert.Equal(new SceneModelBuilder(ModelCatalog.Default).Fixtures(Project(nodes)).Model.Bounds, moved.Model.Bounds);
    }

    [Fact]
    public void FixedMeshesAreReusedUntilTheSceneGeometryChanges()
    {
        var builder = new SceneModelBuilder();
        var machine = (ProcessorNodeDefinition)Machine().Network.Nodes[0];
        var original = builder.Fixtures(Project((machine, 10, 4)));
        var edited = machine with { Processor = new ProcessorDefinition(30), Routing = RoutingDefinition.None };

        Assert.Same(original, builder.Fixtures(Project((edited, 10, 4))));
        var moved = builder.Fixtures(Project((edited, 11, 4)));
        Assert.NotSame(original, moved);
        Assert.Equal(9.75, Rounded(moved.Model.Bounds).X);

        var a = new WaypointNodeDefinition("a", RoutingDefinition.None);
        var b = new WaypointNodeDefinition("b", RoutingDefinition.None);
        var disconnected = builder.Fixtures(Project((a, 3, 4), (b, 7, 4)));
        var connected = builder.Fixtures(Project((a with { Routing = RoutingDefinition.To("b") }, 3, 4), (b, 7, 4)));
        Assert.NotSame(disconnected, connected);
        Assert.True(connected.Model.Bounds.SizeX > disconnected.Model.Bounds.SizeX);
    }

    [Fact]
    public void Turned_things_turn_about_their_centre()
    {
        var cart = new SceneObject(SceneKind.Vehicle, "carros", 10, 5, 0, 1.2, 0.8, 0.45) { Angle = 90 };
        var bounds = Rounded(new SceneModelBuilder().Contents([cart]).Model.Bounds);
        Assert.Equal(new Rect3D(9.6, 0, 4.4, 0.8, 0.45, 1.2), bounds);
    }

    [Fact]
    public void A_model_replaces_the_simple_shape_without_deforming_and_lifts_what_sits_on_it()
    {
        var folder = Folder(("maquina.obj", Cube()));
        try
        {
            var catalog = new ModelCatalog(folder, new Dictionary<ModelSlot, ModelEntry> { [ModelSlot.Machine] = new("maquina.obj") });
            var builder = new SceneModelBuilder(catalog);
            var scene = builder.Fixtures(Machine());
            // The 1 m cube grows to the 2 m side of the 2,5 × 2 m footprint, as tall as it is wide.
            Assert.Equal(new Rect3D(9, 0, 3, 2, 2, 2), Rounded(scene.Model.Bounds));
            Assert.All(Geometries(scene.Model), part => Assert.Equal("maquina", scene.Owner(part, 0)));
            Assert.Empty(catalog.Problems);

            // The light and the parts on top of the machine stand on the model.
            var light = new SceneObject(SceneKind.Light, "maquina", 10.95, 3.3, 1.2, 0.3, 0.3, 0.35) { Light = MachineLight.Working };
            Assert.Equal(2, Rounded(builder.Contents([light]).Model.Bounds).Y);
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void A_missing_or_broken_model_falls_back_to_the_simple_shape_and_is_reported_once()
    {
        var folder = Folder(("roto.obj", "v 0 0 0\nf 1 2 3\n"));
        try
        {
            var catalog = new ModelCatalog(folder, new Dictionary<ModelSlot, ModelEntry>
            {
                [ModelSlot.Machine] = new("no-esta.obj"), [ModelSlot.Sink] = new("roto.obj")
            });
            var builder = new SceneModelBuilder(catalog);
            var project = Project((new ProcessorNodeDefinition("maquina", new ProcessorDefinition(1), Out), 10, 4), (new SinkNodeDefinition("salida"), 20, 4));
            // Both simple shapes: the grey bodies share one mesh, each band has its role colour.
            var parts = Geometries(builder.Fixtures(project).Model);
            Assert.Equal(3, parts.Length);
            Assert.Equal(2, ((MeshGeometry3D)parts.Single(part => ColorOf(part) == ScenePalette.Body).Geometry).Positions.Count / 24);
            builder.Fixtures(project);
            Assert.Equal(2, catalog.Problems.Count);
            Assert.Contains(catalog.Problems, problem => problem.Contains("no-esta.obj"));
            Assert.Contains(catalog.Problems, problem => problem.Contains("roto.obj") && problem.Contains("Línea 2"));
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void A_belt_model_repeats_its_stretch_along_the_belt()
    {
        var folder = Folder(("tramo.obj", Cube(width: 1, height: 0.5, depth: 1)));
        try
        {
            var catalog = new ModelCatalog(folder, new Dictionary<ModelSlot, ModelEntry> { [ModelSlot.Conveyor] = new("tramo.obj", Repeat: true) });
            var scene = new SceneModelBuilder(catalog).Fixtures(Project((new ConveyorNodeDefinition("cinta", new ConveyorDefinition(8, 1, 0.5), Out), 10, 5)));
            Assert.Equal(8, Geometries(scene.Model).Length);
            Assert.Equal(new Rect3D(6, 0, 4.5, 8, 0.5, 1), Rounded(scene.Model.Bounds));
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void A_model_can_be_turned_to_face_along_the_plan()
    {
        var folder = Folder(("larga.obj", Cube(width: 2, height: 1, depth: 1)));
        try
        {
            var catalog = new ModelCatalog(folder, new Dictionary<ModelSlot, ModelEntry> { [ModelSlot.Machine] = new("larga.obj", Turn: 90) });
            var placed = catalog.For(ModelSlot.Machine);
            Assert.NotNull(placed);
            Assert.Equal((1d, 2d, 1d), (Math.Round(placed!.Width, 6), Math.Round(placed.Depth, 6), Math.Round(placed.Height, 6)));
            Assert.Same(placed, catalog.For(ModelSlot.Machine));
            Assert.Null(catalog.For(ModelSlot.Queue));
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void The_models_that_come_with_the_application_load_with_their_colours()
    {
        var catalog = new ModelCatalog(Path.Combine(AppContext.BaseDirectory, "Models"), ModelCatalog.Bundled);
        foreach (var slot in ModelCatalog.Bundled.Keys)
        {
            var placed = catalog.For(slot);
            Assert.NotNull(placed);
            Assert.All(placed!.Pieces, piece => Assert.True(piece.Geometry.Bounds.SizeY > 0));
            // The kit paints with one image of colours: its pieces carry it, not a plain grey.
            Assert.Contains(placed.Pieces, piece => piece.Material is DiffuseMaterial { Brush: ImageBrush });
        }
        Assert.Empty(catalog.Problems);
        Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, "Models", "CREDITOS.txt")));
    }

    [Fact]
    public void Logic_tokens_wear_their_symbol_on_top()
    {
        var scene = new SceneModelBuilder().Fixtures(Project((new WaitNodeDefinition("esperar", new WaitDefinition(WaitRule.Batch, 2), Out), 4, 4)));
        var parts = Geometries(scene.Model);
        Assert.Contains(parts, part => part.Material is DiffuseMaterial { Brush: DrawingBrush });
        Assert.All(parts, part => Assert.Equal("esperar", scene.Owner(part, 0)));
    }

    [Fact]
    public void Switching_views_cancels_pending_routes_and_3D_tools_are_exclusive()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        vm.ConnectCommand.Execute(null);
        Assert.True(vm.IsConnecting);

        vm.ToggleViewCommand.Execute(null);
        Assert.Equal((true, false, false), (vm.Is3D, vm.Is2D, vm.IsConnecting));
        Assert.True(vm.ConnectCommand.CanExecute(null));
        vm.IsMove3D = true;
        vm.ConnectCommand.Execute(null);
        Assert.True(vm.IsConnecting);
        Assert.False(vm.IsMove3D);
        vm.IsMove3D = true;
        Assert.False(vm.IsConnecting);
        vm.SelectCommand.Execute(null);
        Assert.False(vm.IsMove3D);
        Assert.Equal(("Ver en 2D", "Arrastrar: girar · Botón derecho: desplazar · Rueda: zoom"), (vm.ViewLabel, vm.ViewHint));
        Assert.StartsWith("Vista 3D", vm.Status);

        Assert.True(vm.SelectNode("cola"));
        vm.DeleteCommand.Execute(null);
        Assert.DoesNotContain(vm.Project.Network.Nodes, node => node.Id == "cola");
        vm.UndoCommand.Execute(null);
        Assert.Contains(vm.Project.Network.Nodes, node => node.Id == "cola");

        vm.ToggleViewCommand.Execute(null);
        Assert.Equal((false, "Ver en 3D", "Rueda: zoom"), (vm.Is3D, vm.ViewLabel, vm.ViewHint));
        Assert.True(vm.ConnectCommand.CanExecute(null));
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }

    private static Rect3D Rounded(Rect3D r) => new(Math.Round(r.X, 6), Math.Round(r.Y, 6), Math.Round(r.Z, 6), Math.Round(r.SizeX, 6), Math.Round(r.SizeY, 6), Math.Round(r.SizeZ, 6));
}
