using Simulador.Engine;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class PlantSceneTests
{
    private static readonly RoutingDefinition Out = RoutingDefinition.To("salida");

    private static SimulationProject Project(params (FlowNodeDefinition Node, double X, double Y)[] nodes) => new("planta",
        new NetworkDefinition(nodes.Select(pair => pair.Node).ToArray()), new RunSettings(),
        new ProjectLayout(nodes.Select(pair => KeyValuePair.Create(pair.Node.Id, new NodePosition(pair.X, pair.Y)))));

    private static NodeSnapshot State(string id, FlowNodeKind kind, int content = 0) => new(id, kind, content, false, false, 0, 0, null, null, null);

    private static NetworkSnapshot Snapshot(params NodeSnapshot[] nodes) => new(10, 0, 0, nodes, false);

    private static PlantMotion Motion(IReadOnlyList<BeltMotion>? belts = null, IReadOnlyList<VehicleMotion>? vehicles = null) =>
        new(10, belts ?? [], vehicles ?? [], []);

    [Fact]
    public void Tall_elements_stand_on_their_footprint_with_their_height()
    {
        var project = Project(
            (new SourceNodeDefinition("entrada", new SourceDefinition(0, 1, 1), Out), 4, 4),
            (new ProcessorNodeDefinition("maquina", new ProcessorDefinition(1), Out), 10, 4),
            (new SinkNodeDefinition("salida"), 16, 4));
        var bodies = PlantScene.Fixtures(project).Where(item => item.Kind == SceneKind.Body).ToDictionary(item => item.NodeId!);

        Assert.Equal(new SceneObject(SceneKind.Body, "entrada", 4, 4, 0, 2, 2, 1) { Role = FlowNodeKind.Source }, bodies["entrada"]);
        Assert.Equal(new SceneObject(SceneKind.Body, "maquina", 10, 4, 0, 2.5, 2, 1.2) { Role = FlowNodeKind.Processor }, bodies["maquina"]);
        Assert.Equal(new SceneObject(SceneKind.Body, "salida", 16, 4, 0, 2, 2, 0.6) { Role = FlowNodeKind.Sink }, bodies["salida"]);
        Assert.Equal((1d, 1.2, 0.6), (PlantScene.Height(project.Network.Nodes[0]), PlantScene.Height(project.Network.Nodes[1]), PlantScene.Height(project.Network.Nodes[2])));
    }

    [Fact]
    public void A_belt_runs_at_0_8_m_on_legs_at_most_2_m_apart()
    {
        var project = Project((new ConveyorNodeDefinition("cinta", new ConveyorDefinition(8, 1, 0.5), Out), 10, 5));
        var scene = PlantScene.Fixtures(project);

        var band = scene.Single(item => item.Kind == SceneKind.Belt);
        Assert.Equal((10d, 5d, 8d, 0.8), (band.X, band.Y, band.Width, band.Top));
        Assert.Equal("cinta", band.NodeId);
        var legs = scene.Where(item => item.Kind == SceneKind.Leg).ToArray();
        // Five pairs along 8 m: one at each end and three between, under 2 m apart.
        Assert.Equal(10, legs.Length);
        Assert.All(legs, leg => Assert.Equal((0d, band.Z), (leg.Z, leg.Top)));
        var stations = legs.Select(leg => leg.X).Distinct().Order().ToArray();
        Assert.Equal(5, stations.Length);
        Assert.InRange(stations[0], 6, 6.5);
        Assert.InRange(stations[^1], 13.5, 14);
        Assert.All(stations.Zip(stations.Skip(1)), pair => Assert.InRange(pair.Second - pair.First, 0.1, 2));
    }

    [Fact]
    public void A_rack_has_an_upright_per_bay_and_a_shelf_per_level()
    {
        var project = Project((new StorageNodeDefinition("rack", new StorageDefinition(3, 2), Out), 10, 5));
        var scene = PlantScene.Fixtures(project);

        var uprights = scene.Where(item => item.Kind == SceneKind.Leg).ToArray();
        // Bays 8,5–11,5: an upright at each side of each bay, front and back.
        Assert.Equal(8, uprights.Length);
        Assert.Equal([8.5, 9.5, 10.5, 11.5], uprights.Select(item => Math.Round(item.X, 6)).Distinct().Order());
        Assert.All(uprights, item => Assert.Equal(2, item.Top, 6));
        var shelves = scene.Where(item => item.Kind == SceneKind.Shelf).OrderBy(item => item.Z).ToArray();
        Assert.Equal(2, shelves.Length);
        Assert.Equal((3d, 1.2), (shelves[0].Width, shelves[0].Depth));
        Assert.Equal(1, shelves[1].Z - shelves[0].Z, 6);
        Assert.Equal(2, PlantScene.Height(project.Network.Nodes[0]));
    }

    [Fact]
    public void Flat_things_are_painted_and_aisles_are_drawn_once_with_their_angle()
    {
        var project = Project(
            (new QueueNodeDefinition("cola", new QueueDefinition(), Out), 4, 4),
            (new OperatorPoolNodeDefinition("equipo", new OperatorPoolDefinition(2)), 4, 10),
            (new TransporterPoolNodeDefinition("carros", new TransporterPoolDefinition(1, 1)), 10, 10),
            (new WaitNodeDefinition("esperar", new WaitDefinition(WaitRule.Batch, 2), Out), 16, 4),
            (new ResourceNodeDefinition("tarjetas", new ResourceDefinition(2)), 16, 10),
            (new WaypointNodeDefinition("p1", new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("p2"), new RouteDefinition("p3"))), 2, 20),
            (new WaypointNodeDefinition("p2", RoutingDefinition.To("p1")), 8, 20),
            (new WaypointNodeDefinition("p3", RoutingDefinition.None), 2, 26));
        var scene = PlantScene.Fixtures(project);

        var queue = scene.Single(item => item.NodeId == "cola");
        Assert.Equal((SceneKind.Pad, 3d, 1.5, 0.15), (queue.Kind, queue.Width, queue.Depth, queue.Height));
        Assert.Equal((SceneKind.Pad, 3.5, 1.5), (scene.Single(item => item.NodeId == "equipo" && item.Kind == SceneKind.Pad) is var team ? (team.Kind, team.Width, team.Depth) : default));
        Assert.Equal((SceneKind.Pad, 3d, 2d), (scene.Single(item => item.NodeId == "carros") is var fleet ? (fleet.Kind, fleet.Width, fleet.Depth) : default));
        Assert.Equal((SceneKind.Token, FlowNodeKind.Wait, 1.5), (scene.Single(item => item.NodeId == "esperar") is var block ? (block.Kind, block.Role, block.Width) : default));
        Assert.Equal((SceneKind.Token, FlowNodeKind.Resource, 3d), (scene.Single(item => item.NodeId == "tarjetas") is var cards ? (cards.Kind, cards.Role, cards.Width) : default));
        Assert.All(scene.Where(item => item.Kind is SceneKind.Pad or SceneKind.Token), item => Assert.InRange(item.Height, 0.01, 0.15));

        // Operators of a group that does not walk stand on its base, 1,7 m tall.
        var people = scene.Where(item => item.Kind == SceneKind.Operator).ToArray();
        Assert.Equal(2, people.Length);
        Assert.All(people, person => Assert.Equal(("equipo", 1.7), (person.NodeId, person.Height)));
        Assert.All(people, person => Assert.InRange(person.X, 2.25, 5.75));

        // p1–p2 and p2–p1 are the same aisle.
        var aisles = scene.Where(item => item.Kind == SceneKind.Aisle).OrderBy(item => item.Angle).ToArray();
        Assert.Equal(2, aisles.Length);
        Assert.Equal((5d, 20d, 0d, 1d), (aisles[0].X, aisles[0].Y, aisles[0].Angle, aisles[0].Depth));
        Assert.Equal(7, aisles[0].Width, 6);
        Assert.Equal((2d, 23d, 90d), (aisles[1].X, aisles[1].Y, Math.Round(aisles[1].Angle, 6)));
        Assert.Equal(3, scene.Count(item => item.Kind == SceneKind.Pad && item.Role == FlowNodeKind.Waypoint));
    }

    [Fact]
    public void Waiting_parts_sit_on_queues_and_blocks_in_rows_and_layers()
    {
        var project = Project(
            (new QueueNodeDefinition("cola", new QueueDefinition(), Out), 10, 10),
            (new WaitNodeDefinition("esperar", new WaitDefinition(WaitRule.Batch, 2), Out), 20, 10));
        var snapshot = Snapshot(State("cola", FlowNodeKind.Queue, 40), State("esperar", FlowNodeKind.Wait, 3));
        var motion = Motion() with { Waiting = [new WaitingMotion("cola", [2, 1])] };
        var parts = PlantScene.Contents(project, snapshot, motion).Where(item => item.Kind == SceneKind.Part).ToArray();

        var queued = parts.Where(item => item.NodeId == "cola").ToArray();
        Assert.Equal(WaitingMotion.MaxShown, queued.Length);
        Assert.Equal(((int?)2, (int?)1, (int?)null), (queued[0].PartType, queued[1].PartType, queued[2].PartType));
        Assert.All(queued, part => Assert.Equal(PlantScene.PartSize, part.Width));
        // Within the 3 × 1,5 m platform, from its top up in layers.
        Assert.All(queued, part => Assert.InRange(part.X, 8.5 + 0.2, 11.5 - 0.2));
        Assert.All(queued, part => Assert.InRange(part.Y, 9.25 + 0.2, 10.75 - 0.2));
        Assert.Equal(0.15, queued.Min(part => part.Z), 6);
        Assert.True(queued.Max(part => part.Z) > 0.5);
        Assert.Equal(queued.Length, queued.Select(part => (part.X, part.Y, part.Z)).Distinct().Count());
        // The front part is the one nearest the way out (right).
        Assert.Equal(queued.Max(part => part.X), queued[0].X);
        Assert.Equal(3, parts.Count(item => item.NodeId == "esperar"));
    }

    [Fact]
    public void Parts_ride_the_belt_and_fill_the_rack_from_the_bottom()
    {
        var project = Project(
            (new ConveyorNodeDefinition("cinta", new ConveyorDefinition(8, 1, 0.5), Out), 10, 5),
            (new StorageNodeDefinition("rack", new StorageDefinition(3, 2, new ConstantDistribution(5)), Out), 10, 12));
        var snapshot = Snapshot(State("cinta", FlowNodeKind.Conveyor, 2), State("rack", FlowNodeKind.Storage, 4) with { ReadyCount = 1 });
        var motion = Motion(belts: [new BeltMotion("cinta", [6, 1]) { Types = [3, 4] }]);
        var scene = PlantScene.Contents(project, snapshot, motion);

        var riding = scene.Where(item => item.Kind == SceneKind.Part && item.NodeId == "cinta").ToArray();
        // The belt spans x 6–14: a part's front edge is at its position.
        Assert.Equal([(11.8, 3), (6.8, 4)], riding.Select(part => (Math.Round(part.X, 6), part.PartType ?? 0)));
        Assert.All(riding, part => Assert.Equal((5d, 0.8), (part.Y, part.Z)));

        var stored = scene.Where(item => item.Kind == SceneKind.Part && item.NodeId == "rack").ToArray();
        Assert.Equal(4, stored.Length);
        // Bay by bay from the bottom level: bay 1 holds parts 0 and 1, bay 2 parts 2 and 3.
        Assert.Equal([9d, 9d, 10d, 10d], stored.Select(part => part.X));
        Assert.Equal(stored[0].Z + 1, stored[1].Z, 6);
        Assert.Equal(stored[0].Z, stored[2].Z, 6);
        Assert.Equal([false, true, true, true], stored.Select(part => part.Pale));
    }

    [Fact]
    public void Without_motion_a_belt_shows_its_parts_packed_at_the_end()
    {
        var project = Project((new ConveyorNodeDefinition("cinta", new ConveyorDefinition(8, 1, 0.5), Out), 10, 5));
        var parts = PlantScene.Contents(project, Snapshot(State("cinta", FlowNodeKind.Conveyor, 3)), null)
            .Where(item => item.Kind == SceneKind.Part).ToArray();
        Assert.Equal(3, parts.Length);
        Assert.All(parts, part => Assert.InRange(part.X, 12, 14));
        Assert.Equal(parts.Length, parts.Select(part => part.X).Distinct().Count());
    }

    [Theory]
    [InlineData(false, false, false, false, false, MachineLight.Idle)]
    [InlineData(true, false, false, false, false, MachineLight.Working)]
    [InlineData(true, true, false, false, false, MachineLight.SettingUp)]
    [InlineData(false, false, true, false, false, MachineLight.Blocked)]
    [InlineData(true, false, false, true, false, MachineLight.Down)]
    [InlineData(false, false, false, false, true, MachineLight.OffShift)]
    public void A_machine_has_a_light_with_its_state(bool processing, bool settingUp, bool blocked, bool down, bool offShift, MachineLight expected)
    {
        var project = Project((new ProcessorNodeDefinition("maquina", new ProcessorDefinition(1), Out), 10, 4));
        var state = new NodeSnapshot("maquina", FlowNodeKind.Processor, processing ? 1 : 0, processing, blocked, 0, 0, null, null, null)
        {
            IsSettingUp = settingUp, IsDown = down, IsOffShift = offShift
        };
        var scene = PlantScene.Contents(project, Snapshot(state), Motion());

        var light = scene.Single(item => item.Kind == SceneKind.Light);
        Assert.Equal((expected, "maquina"), (light.Light, light.NodeId));
        // On top of the machine, inside its footprint.
        Assert.Equal(1.2, light.Z, 6);
        Assert.InRange(light.X, 8.75, 11.25);
        Assert.Equal(processing ? 1 : 0, scene.Count(item => item.Kind == SceneKind.Part));
        Assert.All(scene.Where(item => item.Kind == SceneKind.Part), part => Assert.Equal(1.2, part.Z, 6));
    }

    [Fact]
    public void While_building_machines_are_idle_and_vehicles_wait_on_their_base()
    {
        var project = Project(
            (new ProcessorNodeDefinition("maquina", new ProcessorDefinition(1), Out), 10, 4),
            (new TransporterPoolNodeDefinition("carros", new TransporterPoolDefinition(3, 1)), 10, 10),
            (new OperatorPoolNodeDefinition("equipo", new OperatorPoolDefinition(2, 1)), 20, 10));
        var scene = PlantScene.Contents(project, null, null);

        Assert.Equal(MachineLight.Idle, scene.Single(item => item.Kind == SceneKind.Light).Light);
        var parked = scene.Where(item => item.Kind == SceneKind.Vehicle).ToArray();
        Assert.Equal(3, parked.Length);
        Assert.All(parked, cart => Assert.Equal(("carros", 1.2, 0.8), (cart.NodeId, cart.Width, cart.Depth)));
        Assert.All(parked, cart => Assert.InRange(cart.X, 8.5, 11.5));
        Assert.All(parked, cart => Assert.InRange(cart.Y, 9, 11));
        // Operators that walk wait on their base until the run says where they are.
        Assert.Equal(2, scene.Count(item => item.Kind == SceneKind.Operator && item.NodeId == "equipo"));
        Assert.DoesNotContain(scene, item => item.Kind == SceneKind.Part);
    }

    [Fact]
    public void Vehicles_carry_their_parts_and_face_where_they_go()
    {
        var project = Project(
            (new TransporterPoolNodeDefinition("carros", new TransporterPoolDefinition(1, 1) { Capacity = 4 }), 10, 10),
            (new OperatorPoolNodeDefinition("equipo", new OperatorPoolDefinition(1, 1)), 20, 10));
        var headings = new SceneHeadings();
        PlantMotion At(double x, double y, int load) => Motion(vehicles: [new VehicleMotion("carros", 0, new PlantPoint(x, y), load, true)]) with
        {
            Cargo = load > 0 ? [new CargoMotion("carros", 0, Enumerable.Repeat(7, load).ToArray())] : [],
            Operators = [new OperatorMotion("equipo", 0, new PlantPoint(x + 10, y), true)]
        };

        PlantScene.Contents(project, Snapshot(), At(10, 10, 0), headings);
        var scene = PlantScene.Contents(project, Snapshot(), At(10, 14, 4), headings);
        var cart = scene.Single(item => item.Kind == SceneKind.Vehicle);
        Assert.Equal((10d, 14d, 90d), (cart.X, cart.Y, Math.Round(cart.Angle, 6)));
        var cargo = scene.Where(item => item.Kind == SceneKind.Part).ToArray();
        // Three of the four on board shown, lined up along the way it faces, on top of it.
        Assert.Equal(3, cargo.Length);
        Assert.All(cargo, part => Assert.Equal((10d, 7, cart.Top), (Math.Round(part.X, 6), part.PartType ?? 0, part.Z)));
        Assert.Equal(3, cargo.Select(part => Math.Round(part.Y, 6)).Distinct().Count());
        var person = scene.Single(item => item.Kind == SceneKind.Operator);
        // Beside where it is, as in the plan: 1,6 m to its left.
        Assert.Equal((18.4, 13.3, 90d), (Math.Round(person.X, 6), Math.Round(person.Y, 6), Math.Round(person.Angle, 6)));

        // Standing still keeps the last heading; going back turns it round.
        Assert.Equal(90, Math.Round(PlantScene.Contents(project, Snapshot(), At(10, 14, 0), headings).Single(item => item.Kind == SceneKind.Vehicle).Angle, 6));
        Assert.Equal(180, Math.Round(PlantScene.Contents(project, Snapshot(), At(8, 14, 0), headings).Single(item => item.Kind == SceneKind.Vehicle).Angle, 6));
    }

    [Fact]
    public void The_bounds_hold_every_footprint_and_the_volume_marks_the_selection()
    {
        var project = Project(
            (new SourceNodeDefinition("entrada", new SourceDefinition(0, 1, 1), Out), 4, 4),
            (new ConveyorNodeDefinition("cinta", new ConveyorDefinition(20, 1, 0.5), Out), 20, 12));
        Assert.Equal(new SceneBounds(3, 3, 30, 12.5), PlantScene.Bounds(project));
        Assert.Equal(new SceneBounds(0, 0, 20, 12), PlantScene.Bounds(Project()));

        var volume = PlantScene.Volume(project, "cinta");
        Assert.NotNull(volume);
        Assert.Equal((20d, 12d, 20d, 1d), (volume!.Value.X, volume.Value.Y, volume.Value.Width, volume.Value.Depth));
        Assert.True(volume.Value.Top >= 0.8 + PlantScene.PartSize);
        Assert.Null(PlantScene.Volume(project, "nada"));
    }

    [Fact]
    public void A_large_store_shows_a_bounded_number_of_parts()
    {
        var project = Project((new StorageNodeDefinition("rack", new StorageDefinition(1000, 100), Out), 600, 5));
        var parts = PlantScene.Contents(project, Snapshot(State("rack", FlowNodeKind.Storage, 100_000) with { ReadyCount = 100_000 }), null)
            .Count(item => item.Kind == SceneKind.Part);
        Assert.Equal(PlantScene.MaxPartsShown, parts);
    }
}
