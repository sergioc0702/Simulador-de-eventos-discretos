using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public class ProductionCatalogTests
{
    [Theory]
    [InlineData(MachinePreset.Robot, 4)]
    [InlineData(MachinePreset.Crane, 10)]
    [InlineData(MachinePreset.Elevator, 8)]
    public async Task HandlingStationsKeepTheirCycleAfterReload(MachinePreset preset, int cycle)
    {
        var editor = EditorDocument.New();
        var source = editor.AddNode(FlowNodeKind.Source, new(1, 1));
        var id = editor.AddNode(FlowNodeKind.Processor, new(6, 1), preset);
        var sink = editor.AddNode(FlowNodeKind.Sink, new(12, 1));
        editor.Connect(source, id);
        editor.Connect(id, sink);
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, editor.Current);
        var json = System.Text.Json.Nodes.JsonNode.Parse(stream.ToArray())!;
        Assert.Equal(32, (int)json["version"]!);
        stream.Position = 0;
        var project = await codec.ReadAsync(stream);
        var machine = Assert.Single(project.Network.Nodes.OfType<ProcessorNodeDefinition>());
        Assert.Equal(preset, MachineCatalog.Of(machine));
        var run = new Simulador.Engine.NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition(source, new(0, 0, 2), RoutingDefinition.To(id)), machine, new SinkNodeDefinition(sink)));
        run.StartRecording();
        run.RunUntil(cycle / 2d);
        Assert.Equal(1, Assert.Single(run.GetMotion().Work).StageIndex);
        run.RunUntil(cycle);
        Assert.Equal(0, run.CompletedCount);
        Assert.True(run.GetNodeSnapshot(source).IsBlocked);
        run.RunUntil(2 * cycle + 1);
        Assert.Equal(new[] { (double)cycle, 2d * cycle }, run.Recording!.Completions.Select(c => c.Completed));
        Assert.Equal(0, run.WorkInProcess);
        json["version"] = 31;
        using var old = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json.ToJsonString()));
        await Assert.ThrowsAsync<ProjectFormatException>(() => codec.ReadAsync(old));
    }

    [Fact]
    public async Task Resource_policies_and_base_request_priority_use_version_28()
    {
        var network = new NetworkDefinition(
            new ProcessorNodeDefinition("m", new ProcessorDefinition(3) { Operators = new OperatorUse("team") { Priority = -2 } }, RoutingDefinition.To("out")),
            new OperatorPoolNodeDefinition("team", new OperatorPoolDefinition(1) { Dispatch = OperatorDispatchMode.Priority }),
            new ResourceNodeDefinition("r", new ResourceDefinition(3) { Dispatch = ResourceDispatch.FirstFit }),
            new SinkNodeDefinition("out"));
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, new SimulationProject("Recursos", network, new RunSettings(10)));
        var json = System.Text.Json.Nodes.JsonNode.Parse(stream.ToArray())!;
        Assert.Equal(28, json["version"]!.GetValue<int>());
        stream.Position = 0;
        var nodes = (await codec.ReadAsync(stream)).Network.Nodes;
        Assert.Equal(-2, ((ProcessorNodeDefinition)nodes[0]).Processor.Operators!.Priority);
        Assert.Equal(OperatorDispatchMode.Priority, ((OperatorPoolNodeDefinition)nodes[1]).Pool.Dispatch);
        Assert.Equal(ResourceDispatch.FirstFit, ((ResourceNodeDefinition)nodes[2]).Resource.Dispatch);
        json["version"] = 27;
        using var older = new MemoryStream(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(json));
        await Assert.ThrowsAsync<ProjectFormatException>(async () => await codec.ReadAsync(older));
    }

    [Fact]
    public async Task Separate_destinations_require_version_27()
    {
        var node = new ProcessorNodeDefinition("abrir", new ProcessorDefinition(1)
            { Split = new SplitDefinition(2) },
            new RoutingDefinition(RoutingRule.ByOutput, new RouteDefinition("a"), new RouteDefinition("b")));
        var project = new SimulationProject("Copias", new NetworkDefinition(node, new SinkNodeDefinition("a"),
            new SinkNodeDefinition("b")), new RunSettings(10));
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        stream.Position = 0;
        var routes = (await codec.ReadAsync(stream)).Network.Nodes[0].Routing;
        Assert.Equal(RoutingRule.ByOutput, routes.Rule);
        Assert.Equal(new[] { "a", "b" }, routes.Routes.Select(r => r.TargetId));
        var json = System.Text.Json.Nodes.JsonNode.Parse(stream.ToArray())!;
        Assert.Equal(27, json["version"]!.GetValue<int>());
        json["version"] = 26;
        using var older = new MemoryStream(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(json));
        await Assert.ThrowsAsync<ProjectFormatException>(async () => await codec.ReadAsync(older));
    }

    [Fact]
    public async Task Advanced_production_settings_require_v26_and_round_trip()
    {
        var source = new SourceDefinition(0, 5, 12) { Quantity = 3, IndependentArrivals = true };
        var machine = new ProcessorDefinition(1)
        {
            Assembly = new AssemblyDefinition(1, new PartCount(1, 1) { Origin = "a" },
                new PartCount(1, 1) { Origin = "b" }) { KeepParts = true },
            Stages = [new ProcessingStage("Descarga", 3) { Team = new OperatorUse("equipo", 2), Priority = 2,
                OnStart = "esta.valor = 1", OnFinish = "esta.valor = 2" }, new ProcessingStage("Fin", 1) { Automatic = true }]
        };
        var split = new ProcessorDefinition(1) { Split = new SplitDefinition(1)
            { UnpackContainer = true, UnpackLimit = 3, ReverseOrder = true } };
        var project = new SimulationProject("Prueba", new NetworkDefinition(
            new SourceNodeDefinition("a", source, RoutingDefinition.To("m")),
            new SourceNodeDefinition("b", source, RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", machine, RoutingDefinition.To("fin")) { Labels = [new("valor", 0)] },
            new ProcessorNodeDefinition("abrir", split, RoutingDefinition.To("fin")),
            new OperatorPoolNodeDefinition("equipo", new OperatorPoolDefinition(2)),
            new SinkNodeDefinition("fin")), new RunSettings(60));
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        var json = System.Text.Json.Nodes.JsonNode.Parse(stream.ToArray())!;
        Assert.Equal(26, json["version"]!.GetValue<int>());
        stream.Position = 0;
        var nodes = (await codec.ReadAsync(stream)).Network.Nodes;
        Assert.Equal(source, ((SourceNodeDefinition)nodes[0]).Source);
        Assert.Equal(machine, ((ProcessorNodeDefinition)nodes[2]).Processor);
        Assert.Equal(split, ((ProcessorNodeDefinition)nodes[3]).Processor);
        json["version"] = 25;
        using var older = new MemoryStream(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(json));
        await Assert.ThrowsAsync<ProjectFormatException>(async () => await codec.ReadAsync(older));
    }

    [Fact]
    public async Task Presets_survive_history_and_project_storage()
    {
        foreach (var preset in Enum.GetValues<MachinePreset>())
        {
            var editor = EditorDocument.New();
            var id = editor.AddNode(FlowNodeKind.Processor, new NodePosition(0, 0), preset);
            Assert.True(editor.Undo());
            Assert.Empty(editor.Current.Network.Nodes);
            Assert.True(editor.Redo());
            editor.Connect(id, editor.AddNode(FlowNodeKind.Sink, new NodePosition(6, 0)));
            if (preset is MachinePreset.Inspection or MachinePreset.Sorting)
            {
                editor.Connect(id, editor.AddNode(FlowNodeKind.Sink, new NodePosition(6, 4)));
                editor.Connect(id, editor.AddNode(FlowNodeKind.Sink, new NodePosition(6, 8)));
                var routes = editor.Current.Network.Nodes[0].Routing.Routes;
                if (preset == MachinePreset.Sorting)
                    Assert.Equal(new int?[] { 1, 2, null }, routes.Select(r => r.Type));
                else
                    Assert.Equal(new double[] { 90, 7, 3 }, routes.Select(r => (double)r.Weight));
            }
            var codec = new JsonProjectCodec();
            using var stream = new MemoryStream();
            await codec.WriteAsync(stream, editor.Current);
            stream.Position = 0;
            var read = await codec.ReadAsync(stream);
            Assert.Equal(preset, MachineCatalog.Of((ProcessorNodeDefinition)read.Network.Nodes[0]));
        }
    }

    [Fact]
    public async Task Timed_queue_survives_storage()
    {
        var queue = new QueueDefinition(6, QueueDiscipline.Lifo) { ReleaseSize = 3, ReleaseWait = 5 };
        var project = new SimulationProject("Lotes", new NetworkDefinition(
            new QueueNodeDefinition("cola", queue, RoutingDefinition.To("fin")), new SinkNodeDefinition("fin")), new RunSettings(60));
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        stream.Position = 0;
        Assert.Equal(queue, ((QueueNodeDefinition)(await codec.ReadAsync(stream)).Network.Nodes[0]).Queue);
    }
}
