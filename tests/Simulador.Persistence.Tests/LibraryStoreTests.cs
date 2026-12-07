using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class LibraryStoreTests
{
    [Fact]
    public async Task OpenOutputsAndRelativePositionsRoundTripIntoTwoIndependentCells()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(folder.FullName, "celda.simcelda");
            var project = new SimulationProject("Planta", new NetworkDefinition(
                new QueueNodeDefinition("cola", new(7), RoutingDefinition.To("m")),
                new ProcessorNodeDefinition("m", new(3), RoutingDefinition.To("out")), new SinkNodeDefinition("out")),
                new(), new ProjectLayout(new Dictionary<string, NodePosition> { ["cola"] = new(10, 20), ["m"] = new(13, 21) }));
            var cell = new EditorDocument(project).CopyNodes(["cola", "m"]);
            var store = new JsonLibraryStore();
            await store.SaveAsync(path, cell);
            var loaded = await store.LoadAsync(path);
            Assert.Equal(new NodePosition(3, 1), loaded.Positions["m"]);
            Assert.Empty(loaded.Nodes.Last().Routing.Routes);
            var target = EditorDocument.New();
            var first = target.Paste(loaded, new(1, 1));
            var second = target.Paste(loaded, new(20, 1));
            Assert.Equal(first[1], target.Current.Network.Nodes[0].Routing.Routes.Single().TargetId);
            Assert.Equal(second[1], target.Current.Network.Nodes[2].Routing.Routes.Single().TargetId);
            Assert.Equal(7, Assert.IsType<QueueNodeDefinition>(loaded.Nodes[0]).Queue.Capacity);
            var json = JsonNode.Parse(await File.ReadAllTextAsync(path))!;
            Assert.Equal("simulador-celda", json["format"]!.GetValue<string>());
            json["version"] = 99;
            await File.WriteAllTextAsync(path, json.ToJsonString());
            Assert.Equal(ProjectFormatError.UnsupportedVersion,
                (await Assert.ThrowsAsync<ProjectFormatException>(() => store.LoadAsync(path))).Error);
        }
        finally { folder.Delete(true); }
    }

    [Fact]
    public async Task IncompleteResourceSelectionCannotOverwriteExistingCell()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(folder.FullName, "celda.simcelda");
            var editor = new EditorDocument(new("Recursos", new NetworkDefinition(
                new ProcessorNodeDefinition("m", new ProcessorDefinition(3) { Operators = new("grupo") }, RoutingDefinition.To("out")),
                new OperatorPoolNodeDefinition("grupo", new(2)), new SinkNodeDefinition("out")), new()));
            var store = new JsonLibraryStore();
            await store.SaveAsync(path, editor.CopyNodes(["m", "grupo"]));
            var before = await File.ReadAllTextAsync(path);
            await Assert.ThrowsAsync<ArgumentException>(() => store.SaveAsync(path, editor.CopyNodes(["m"])));
            Assert.Equal(before, await File.ReadAllTextAsync(path));
            var target = EditorDocument.New();
            var ids = target.Paste(await store.LoadAsync(path), new(0, 0));
            Assert.Equal(ids[1], Assert.IsType<ProcessorNodeDefinition>(target.Current.Network.Nodes[0]).Processor.Operators!.PoolId);
        }
        finally { folder.Delete(true); }
    }
}
