using Simulador.Application.Editing;
using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class EditorConveyorTests
{
    private static (EditorDocument Editor, string Belt) Line()
    {
        var editor = EditorDocument.New();
        var source = editor.AddNode(FlowNodeKind.Source, new(0, 0));
        var belt = editor.AddNode(FlowNodeKind.Conveyor, new(200, 0));
        var sink = editor.AddNode(FlowNodeKind.Sink, new(400, 0));
        editor.Connect(source, belt);
        editor.Connect(belt, sink);
        return (editor, belt);
    }

    [Fact]
    public void A_new_belt_is_ten_metres_at_one_metre_per_second()
    {
        var (editor, belt) = Line();
        Assert.Equal("cinta_1", belt);
        var node = Assert.IsType<ConveyorNodeDefinition>(editor.Current.Network.Nodes.Single(n => n.Id == belt));
        Assert.Equal(new ConveyorDefinition(10, 1, 1), node.Conveyor);
        Assert.Equal("salida_1", Assert.Single(node.Routing.Routes).TargetId);
        Assert.Empty(editor.Validate());
    }

    [Fact]
    public void A_pasted_belt_keeps_its_settings_and_edits_are_undone()
    {
        var (editor, belt) = Line();
        var node = (ConveyorNodeDefinition)editor.Current.Network.Nodes.Single(n => n.Id == belt);
        editor.ReplaceNode(node with { Conveyor = new ConveyorDefinition(6, 0.5, 2) });
        var pasted = Assert.Single(editor.Paste(editor.CopyNodes([belt]), new(0, 300)));
        Assert.Equal(new ConveyorDefinition(6, 0.5, 2),
            ((ConveyorNodeDefinition)editor.Current.Network.Nodes.Single(n => n.Id == pasted)).Conveyor);
        editor.Undo();
        editor.Undo();
        Assert.Equal(new ConveyorDefinition(10, 1, 1), ((ConveyorNodeDefinition)editor.Current.Network.Nodes.Single(n => n.Id == belt)).Conveyor);
    }

    [Fact]
    public async Task A_belt_in_the_project_delays_parts_and_has_no_utilization()
    {
        var (editor, _) = Line();
        var result = await new ProjectRunner().RunAsync(editor.Current);
        // Source: 4 parts every 10 s from 0; the belt takes 10 s; horizon 40 → leave at 10, 20 and 30.
        Assert.Equal(3, result.Snapshot.CompletedCount);
        Assert.Equal(10, result.Snapshot.Statistics.MeanCompletedTimeInSystem, 12);
        var window = Assert.Single(result.Experiment!.Replications).Window;
        Assert.True(double.IsNaN(window.Nodes.Single(n => n.Id == "cinta_1").Utilization));
    }
}
