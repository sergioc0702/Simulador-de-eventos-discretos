using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Engine;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class FullPlantAuditTests
{
    [Theory]
    [InlineData(42)]
    [InlineData(7)]
    [InlineData(2026)]
    public async Task AllCatalogEntriesRunTogetherAndReplayAfterSaving(int seed)
    {
        var editor = EditorDocument.New();
        var next = 0;
        string Add(FlowNodeKind kind, MachinePreset preset = MachinePreset.Simple) =>
            editor.AddNode(kind, new(5 * ++next, 5), preset);
        string Machine(MachinePreset preset) => Add(MachineCatalog.Kind(preset), preset);
        T Node<T>(string id) where T : FlowNodeDefinition =>
            Assert.IsType<T>(editor.Current.Network.Nodes.Single(n => n.Id == id));
        string Feed(int type, int count)
        {
            var id = Add(FlowNodeKind.Source);
            editor.ReplaceNode(Node<SourceNodeDefinition>(id) with
            {
                Source = new(0, 3, count) { Types = [new TypeShare(type, 1)] }
            });
            return id;
        }
        void Link(params string[] ids)
        {
            for (int i = 1; i < ids.Length; i++) editor.Connect(ids[i - 1], ids[i]);
        }

        Add(FlowNodeKind.Resource);
        var team = Add(FlowNodeKind.Operators);
        var fleet = Add(FlowNodeKind.Transporters);
        Link(Add(FlowNodeKind.Waypoint), Add(FlowNodeKind.Waypoint));
        var machine = Add(FlowNodeKind.Processor);
        var station = Node<ProcessorNodeDefinition>(machine);
        editor.ReplaceNode(station with { Processor = station.Processor with { Operators = new OperatorUse(team) } });
        var wait = Add(FlowNodeKind.Wait);
        editor.ReplaceNode(Node<WaitNodeDefinition>(wait) with { Wait = new(WaitRule.Batch, 2) });
        var assign = Add(FlowNodeKind.Assign);
        editor.ReplaceNode(Node<AssignNodeDefinition>(assign) with { Assign = new() { NewType = 1 } });
        var inspection = Machine(MachinePreset.Inspection);
        var sorter = Machine(MachinePreset.Sorting);
        var production = Add(FlowNodeKind.Sink);
        var rejected = Add(FlowNodeKind.Sink);
        var other = Add(FlowNodeKind.Sink);
        var conveyor = Add(FlowNodeKind.Conveyor);
        Link(Feed(2, 4), Add(FlowNodeKind.Queue), assign, wait, Add(FlowNodeKind.Acquire), machine,
            Add(FlowNodeKind.Release), conveyor, Add(FlowNodeKind.Storage), Machine(MachinePreset.Parallel),
            Machine(MachinePreset.Batch), Machine(MachinePreset.Stages), Machine(MachinePreset.Robot),
            Machine(MachinePreset.Crane), Machine(MachinePreset.Elevator), inspection, sorter, production);
        Link(inspection, rejected);
        Link(sorter, other);
        var belt = Node<ConveyorNodeDefinition>(conveyor);
        editor.ReplaceNode(belt with { Routing = new RoutingDefinition(RoutingRule.Fixed, belt.Routing.Routes[0]) { TransporterId = fleet } });

        var assembly = Machine(MachinePreset.Assembly);
        var sync = Add(FlowNodeKind.Synchronize);
        var assembled = Add(FlowNodeKind.Sink);
        Link(Feed(1, 2), sync, assembly, Machine(MachinePreset.Split), assembled);
        Link(Feed(2, 2), sync);
        var pack = Machine(MachinePreset.Pack);
        var unpacked = Add(FlowNodeKind.Sink);
        Link(Feed(1, 4), pack, Machine(MachinePreset.Unpack), unpacked);
        Link(Feed(2, 2), pack);
        var people = Add(FlowNodeKind.Sink);
        var liquid = Add(FlowNodeKind.Sink);
        Link(Machine(MachinePreset.People), Machine(MachinePreset.Walkway), people);
        Link(Machine(MachinePreset.Water), Machine(MachinePreset.Tank), Machine(MachinePreset.Valve),
            Machine(MachinePreset.Pipe), liquid);

        var catalog = Enum.GetValues<FlowNodeKind>().SelectMany(k => MachineCatalog.Presets(k).Select(p => (k, p))).ToHashSet();
        Assert.Equal(33, catalog.Count);
        double[] Execute(SimulationProject project)
        {
            project.Validate();
            Assert.True(catalog.SetEquals(project.Network.Nodes.Select(n => (NodeKinds.Of(n), MachineCatalog.Of(n)))));
            var run = new NetworkRun(project.Network, seed, positions: project.Layout!.Positions.ToDictionary(
                p => p.Key, p => new PlantPoint(p.Value.X, p.Value.Y)));
            run.StartRecording();
            run.RunUntil(project.Run.Horizon);
            long Received(string id) => run.GetNodeSnapshot(id).ReceivedCount;
            Assert.Equal(4, Received(people));
            Assert.Equal(4, Received(liquid));
            Assert.Equal(6, Received(unpacked));
            Assert.Equal(4, Received(assembled));
            Assert.Equal(4, Received(production) + Received(rejected) + Received(other));
            Assert.True(Received(production) > 0);
            Assert.Equal(0, Received(other));
            Assert.Equal(4, run.GetNodeSnapshot(fleet).Trips);
            Assert.Equal(0, run.WorkInProcess);
            Assert.Equal(22, run.CompletedCount);
            return run.Recording!.Completions.Select(c => c.Completed).ToArray();
        }
        var codec = new JsonProjectCodec();
        using var sample = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "auditoria-33.sim.json"));
        var model = await codec.ReadAsync(sample);
        var plant = editor.Current with { Layout = model.Layout, Run = new RunSettings(5000, seed) };
        var baseline = Execute(plant);
        using var stream = new MemoryStream();
        Assert.Equal(baseline, Execute(model));
        await codec.WriteAsync(stream, plant);
        stream.Position = 0;
        Assert.Equal(baseline, Execute(await codec.ReadAsync(stream)));
    }
}
