using Simulador.Application.Editing;
using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class StorageEditorTests
{
    [Fact]
    public async Task The_paused_inventory_matches_the_published_huecos_and_updates_after_an_order()
    {
        var project = new SimulationProject("Almacén", new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 1, 2), RoutingDefinition.To("almacen")),
            new StorageNodeDefinition("almacen", new StorageDefinition(2, 2) { Picking = new([new("Venta", 5, null, 1)]) },
                RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")), new RunSettings(10));
        var session = new RunSession(project);
        Assert.Throws<InvalidOperationException>(() => session.ReadStorage("almacen"));
        Assert.Equal(RunStop.Paused, await session.RunAsync(stopAt: 3));
        var inventory = session.ReadStorage("almacen");
        Assert.Equal(3, inventory.Time);
        Assert.Equal(inventory.Occupied.ToArray(), Assert.Single(session.Motion.Storage).Occupied.ToArray());
        Assert.Equal((1, 1), (inventory.Occupied[0].Bay, inventory.Occupied[0].Level));
        Assert.False(Assert.Single(inventory.Orders).IsActive);

        Assert.Equal(RunStop.Finished, await session.RunAsync());
        var finished = session.ReadStorage("almacen");
        Assert.Equal(1, Assert.Single(finished.Orders).Picked);
        var left = Assert.Single(finished.Occupied);
        Assert.Equal((1, 2), (left.Bay, left.Level));

        var rendered = Assert.Single(PlantScene.Contents(project, session.Latest, session.Motion),
            part => part.Kind == SceneKind.Part && part.NodeId == "almacen");
        Assert.True(rendered.Z >= PlantScene.LevelHeight);
    }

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
