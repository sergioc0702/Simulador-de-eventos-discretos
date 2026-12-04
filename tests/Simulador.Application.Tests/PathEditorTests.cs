using Simulador.Application.Editing;
using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class PathEditorTests
{
    /// <summary>s (0,0) → carros → out (20,0), with waypoints over each end (2 m up) not yet joined.</summary>
    private static EditorDocument Plant()
    {
        var editor = new EditorDocument(new SimulationProject("Pasillos", new NetworkDefinition(
                new SourceNodeDefinition("s", new SourceDefinition(0, 1000, 1), new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("out")) { TransporterId = "carros" }),
                new TransporterPoolNodeDefinition("carros", new TransporterPoolDefinition(1, 1)),
                new SinkNodeDefinition("out")), new RunSettings(100),
            new ProjectLayout([new("s", new(0, 0)), new("carros", new(0, 0)), new("out", new(20, 0))])));
        Assert.Equal("paso_1", editor.AddNode(FlowNodeKind.Waypoint, new NodePosition(0, 2)));
        Assert.Equal("paso_2", editor.AddNode(FlowNodeKind.Waypoint, new NodePosition(20, 2)));
        return editor;
    }

    [Fact]
    public void Waypoints_join_only_each_other_and_once()
    {
        var editor = Plant();
        Assert.Equal(new WaypointNodeDefinition("paso_1", RoutingDefinition.None).Routing.Routes, editor.Current.Network.Nodes[3].Routing.Routes);
        Assert.Equal((1, 1), PlantGeometry.Footprint(editor.Current.Network.Nodes[3]));
        Assert.Contains("puntos de paso", Assert.Throws<ArgumentException>(() => editor.Connect("paso_1", "out")).Message);
        Assert.Contains("puntos de paso", Assert.Throws<ArgumentException>(() => editor.Connect("s", "paso_1")).Message);
        editor.Connect("paso_1", "paso_2");
        Assert.Equal("paso_2", editor.Current.Network.Nodes[3].Routing.Routes.Single().TargetId);
        // An aisle goes both ways, so the reverse one already exists.
        Assert.Contains("ya existe", Assert.Throws<ArgumentException>(() => editor.Connect("paso_2", "paso_1")).Message);
        Assert.Empty(editor.Validate()); // waypoints need no destinations
    }

    [Fact]
    public void A_group_cut_off_by_the_aisles_is_reported()
    {
        var editor = Plant();
        Assert.Equal(["out: no hay pasillo hasta «carros»; une con tramos los puntos de paso más cercanos a los dos."], editor.Validate());
        editor.Connect("paso_1", "paso_2");
        Assert.Empty(editor.Validate());
    }

    [Fact]
    public async Task Removing_a_waypoint_removes_its_aisles_and_runs_follow_them()
    {
        var editor = Plant();
        editor.Connect("paso_1", "paso_2");
        // s (0,0) → paso_1 → paso_2 → out (20,0): 2 + 20 + 2 m at 1 m/s.
        var result = await new ProjectRunner().RunAsync(editor.Current);
        Assert.Equal(24, result.Snapshot.Statistics.MeanCompletedTimeInSystem, 12);
        Assert.DoesNotContain(result.Snapshot.Nodes, node => node.Kind == FlowNodeKind.Waypoint && node.Content != 0);
        editor.RemoveNode("paso_2");
        Assert.Empty(editor.Current.Network.Nodes.Single(node => node.Id == "paso_1").Routing.Routes);
        // With one waypoint left both ends reach it: s → paso_1 → out.
        result = await new ProjectRunner().RunAsync(editor.Current);
        Assert.Equal(2 + Math.Sqrt(20 * 20 + 2 * 2), result.Snapshot.Statistics.MeanCompletedTimeInSystem, 9);
    }
}
