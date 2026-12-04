using Simulador.Application.Editing;
using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class StorageEditorTests
{
    [Fact]
    public async Task A_storage_is_added_connected_and_run()
    {
        var editor = new EditorDocument(new SimulationProject("Almacén", new NetworkDefinition(
                new SourceNodeDefinition("s", new SourceDefinition(0, 1, 3), RoutingDefinition.To("out")), new SinkNodeDefinition("out")),
            new RunSettings(100)));
        var id = editor.AddNode(FlowNodeKind.Storage, new NodePosition(10, 4));
        Assert.Equal("almacen_1", id);
        var storage = Assert.IsType<StorageNodeDefinition>(editor.Current.Network.Nodes[2]);
        Assert.Equal(new StorageDefinition(4, 3), storage.Storage);
        Assert.Equal((4, 1.2), PlantGeometry.Footprint(storage));
        Assert.Equal((10, 1.2), PlantGeometry.Footprint(storage with { Storage = new StorageDefinition(10, 2) }));
        editor.Connect(id, "out");
        editor.ReplaceNode((SourceNodeDefinition)editor.Current.Network.Nodes[0] with { Routing = RoutingDefinition.To(id) });
        editor.ReplaceNode((StorageNodeDefinition)editor.Current.Network.Nodes[2] with { Storage = new StorageDefinition(4, 3, 7) });
        Assert.Empty(editor.Validate());
        var result = await new ProjectRunner().RunAsync(editor.Current);
        Assert.Equal(7, result.Snapshot.Statistics.MeanCompletedTimeInSystem, 12);
        Assert.Equal(7, result.Snapshot.Nodes.Single(node => node.Id == id).MeanStayTime, 12);
    }
}
