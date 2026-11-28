using Simulador.Application.Editing;
using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class EditorDocumentTests
{
    [Fact]
    public async Task User_can_build_connect_and_run_reference_line()
    {
        var editor = EditorDocument.New();
        var source = editor.AddNode(FlowNodeKind.Source, new(10, 10));
        var queue = editor.AddNode(FlowNodeKind.Queue, new(200, 10));
        var machine = editor.AddNode(FlowNodeKind.Processor, new(400, 10));
        var sink = editor.AddNode(FlowNodeKind.Sink, new(600, 10));
        Assert.Equal(3, editor.Validate().Count);
        editor.Connect(source, queue);
        editor.Connect(queue, machine);
        editor.Connect(machine, sink);
        editor.SetProject("Referencia", new RunSettings(40));
        Assert.Empty(editor.Validate());
        var result = await new ProjectRunner().RunAsync(editor.Current);
        Assert.Equal(ExecutionStatus.Completed, result.Status);
        Assert.Equal(4, result.Snapshot.CompletedCount);
        Assert.Equal(4, result.Snapshot.Statistics.MeanCompletedTimeInSystem);
        Assert.Equal(0.4, result.Snapshot.Statistics.MeanWorkInProcess, 12);
    }

    [Fact]
    public void Connecting_second_destination_switches_fixed_rule_to_round_robin()
    {
        var editor = EditorDocument.New();
        var source = editor.AddNode(FlowNodeKind.Source, new(0, 0));
        var a = editor.AddNode(FlowNodeKind.Sink, new(200, 0));
        var b = editor.AddNode(FlowNodeKind.Sink, new(200, 100));
        editor.Connect(source, a);
        editor.Connect(source, b);
        var node = editor.Current.Network.Nodes[0];
        Assert.Equal(RoutingRule.RoundRobin, node.Routing.Rule);
        Assert.Equal(new[] { a, b }, node.Routing.Routes.Select(route => route.TargetId));
        Assert.Throws<ArgumentException>(() => editor.Connect(source, a));
        Assert.Throws<ArgumentException>(() => editor.Connect(a, source));
        Assert.Throws<ArgumentException>(() => editor.Connect(source, source));
    }

    [Fact]
    public void Removing_node_removes_its_layout_and_incoming_edges()
    {
        var editor = EditorDocument.New();
        var source = editor.AddNode(FlowNodeKind.Source, new(10, 10));
        var sink = editor.AddNode(FlowNodeKind.Sink, new(200, 10));
        editor.Connect(source, sink);
        editor.RemoveNode(sink);
        Assert.False(editor.Current.Layout!.Positions.ContainsKey(sink));
        Assert.Empty(editor.Current.Network.Nodes.Single().Routing.Routes);
        Assert.Single(editor.Validate());
    }

    [Fact]
    public void Dirty_tracking_does_not_mark_newer_edits_saved_by_an_older_snapshot()
    {
        var editor = EditorDocument.New();
        var id = editor.AddNode(FlowNodeKind.Sink, new(10, 10));
        var saved = editor.Current;
        editor.MarkSaved(saved);
        Assert.False(editor.IsDirty);
        editor.MoveNode(id, new(100, 100));
        editor.MarkSaved(saved);
        Assert.True(editor.IsDirty);
        Assert.Equal(new NodePosition(10, 10), saved.Layout!.Positions[id]);
        Assert.Equal(new NodePosition(100, 100), editor.Current.Layout!.Positions[id]);
        editor.MarkSaved(editor.Current);
        Assert.False(editor.IsDirty);
        editor.MoveNode(id, new(100, 100));
        Assert.False(editor.IsDirty);
    }

    [Fact]
    public void Equivalent_property_application_does_not_create_a_false_dirty_change()
    {
        var editor = EditorDocument.New();
        var id = editor.AddNode(FlowNodeKind.Source, new(10, 10));
        editor.MarkSaved(editor.Current);
        var source = (SourceNodeDefinition)editor.Current.Network.Nodes[0];
        editor.ReplaceNode(source with { Source = source.Source with { }, Routing = new RoutingDefinition(RoutingRule.Fixed) });
        Assert.False(editor.IsDirty);
        editor.ReplaceNode(source with { Source = source.Source with { Count = 10 } });
        Assert.True(editor.IsDirty);
        Assert.Equal(id, editor.Current.Network.Nodes[0].Id);
    }

    [Fact]
    public void Missing_layout_is_filled_without_changing_model_order()
    {
        var project = new SimulationProject("Importado", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 1, 1), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")), new RunSettings(10));
        var editor = new EditorDocument(project);
        Assert.Equal(2, editor.Current.Layout!.Positions.Count);
        Assert.Equal(new[] { "s", "out" }, editor.Current.Network.Nodes.Select(node => node.Id));
        Assert.False(editor.IsDirty);
        editor.Current.Validate();
    }

    [Fact]
    public void Layout_copies_input_and_rejects_invalid_coordinates_and_unknown_ids()
    {
        var positions = new Dictionary<string, NodePosition> { ["a"] = new(20, 30) };
        var layout = new ProjectLayout(positions);
        positions["a"] = new(40, 50);
        Assert.Equal(new NodePosition(20, 30), layout.Positions["a"]);
        Assert.Throws<ArgumentException>(() => layout.Validate(["b"]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ProjectLayout(new Dictionary<string, NodePosition> { ["a"] = new(double.NaN, 1) }));
        var editor = EditorDocument.New();
        Assert.Throws<ArgumentOutOfRangeException>(() => editor.AddNode(FlowNodeKind.Queue, new(-1, 0)));
    }
}
