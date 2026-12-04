using Simulador.Application.Editing;
using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class EditorTransporterTests
{
    private static (EditorDocument Editor, string Fleet, string Source, string Sink) WithFleet()
    {
        var editor = EditorDocument.New();
        var source = editor.AddNode(FlowNodeKind.Source, new(2, 2));
        var sink = editor.AddNode(FlowNodeKind.Sink, new(22, 2));
        var fleet = editor.AddNode(FlowNodeKind.Transporters, new(2, 2));
        editor.Connect(source, sink);
        var node = editor.Current.Network.Nodes.Single(n => n.Id == source);
        editor.ReplaceNode(node with { Routing = new RoutingDefinition(node.Routing.Rule, node.Routing.Routes.ToArray()) { TransporterId = fleet } });
        return (editor, fleet, source, sink);
    }

    private static FlowNodeDefinition Node(EditorDocument editor, string id) => editor.Current.Network.Nodes.Single(node => node.Id == id);

    [Fact]
    public void A_new_group_has_one_vehicle_at_one_metre_per_second()
    {
        var (editor, fleet, source, _) = WithFleet();
        Assert.Equal("transporte_1", fleet);
        Assert.Equal(new TransporterPoolDefinition(1, 1), ((TransporterPoolNodeDefinition)Node(editor, fleet)).Fleet);
        Assert.Equal(fleet, Node(editor, source).Routing.TransporterId);
        Assert.Empty(editor.Validate());
        Assert.Equal((3d, 2d), PlantGeometry.Footprint(Node(editor, fleet)));
    }

    [Fact]
    public void Groups_cannot_be_connected_with_arrows()
    {
        var (editor, fleet, source, sink) = WithFleet();
        Assert.Contains("transportadores", Assert.Throws<ArgumentException>(() => editor.Connect(fleet, sink)).Message);
        Assert.Throws<ArgumentException>(() => editor.Connect(source, fleet));
    }

    [Fact]
    public void New_connections_keep_the_transporter_and_removing_the_group_hands_over_directly()
    {
        var (editor, fleet, source, _) = WithFleet();
        var other = editor.AddNode(FlowNodeKind.Sink, new(22, 10));
        editor.Connect(source, other);
        Assert.Equal(fleet, Node(editor, source).Routing.TransporterId);
        editor.RemoveNode(fleet);
        Assert.Null(Node(editor, source).Routing.TransporterId);
        Assert.Empty(editor.Validate());
        editor.Undo();
        Assert.Equal(fleet, Node(editor, source).Routing.TransporterId);
    }

    [Fact]
    public void Copies_use_the_copied_group_when_it_was_copied_too()
    {
        var (editor, fleet, source, sink) = WithFleet();
        var alone = editor.Paste(editor.CopyNodes([source]), new(2, 20));
        Assert.Equal(fleet, Node(editor, alone[0]).Routing.TransporterId);
        var all = editor.Paste(editor.CopyNodes([source, sink, fleet]), new(2, 40));
        Assert.Equal(all[2], Node(editor, all[0]).Routing.TransporterId);
    }

    [Fact]
    public async Task Runs_measure_the_trip_on_the_plant()
    {
        // 20 m at 1 m/s. Part 1: loaded at 0, delivered at 20. Part 2 (created at 10) waits for the
        // vehicle to come back empty at 40 and arrives at 60. Mean of the two completed: (20 + 50) / 2.
        var (editor, _, _, _) = WithFleet();
        var project = editor.Current with { Run = new RunSettings(100) };
        var result = await new ProjectRunner().RunAsync(project);
        Assert.Equal(35, result.Snapshot.Statistics.MeanCompletedTimeInSystem, 9);
    }
}
