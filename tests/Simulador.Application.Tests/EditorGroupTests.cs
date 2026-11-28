using Simulador.Application.Editing;
using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class EditorGroupTests
{
    [Fact]
    public async Task CopyPasteRemapsAnEntireLineAndIsOneHistoryStep()
    {
        var editor = ReferenceEditor();
        var original = editor.Current;
        var fragment = editor.CopyNodes(["out", "m", "s"]);
        Assert.False(editor.IsDirty);
        var ids = editor.Paste(fragment, new(50, 200));
        Assert.Equal(3, ids.Count);
        Assert.Equal(1, editor.UndoCount);
        Assert.Equal(new[] { "s", "m", "out" }, fragment.Nodes.Select(node => node.Id));
        var pasted = editor.Current.Network.Nodes.Skip(3).ToArray();
        Assert.Equal(ids[1], pasted[0].Routing.Routes.Single().TargetId);
        Assert.Equal(ids[2], pasted[1].Routing.Routes.Single().TargetId);
        Assert.Equal(new NodePosition(50, 200), editor.Current.Layout!.Positions[ids[0]]);
        Assert.Equal(new NodePosition(250, 200), editor.Current.Layout.Positions[ids[1]]);
        Assert.Empty(editor.Validate());
        var run = await new ProjectRunner().RunAsync(editor.Current);
        Assert.Equal(8, run.Snapshot.CompletedCount);
        editor.Undo();
        Assert.Equal(original.Network.Nodes, editor.Current.Network.Nodes);
        Assert.Equal(original.Layout!.Positions, editor.Current.Layout!.Positions);
        Assert.False(editor.IsDirty);
        editor.Redo();
        Assert.Equal(ids, editor.Current.Network.Nodes.Skip(3).Select(node => node.Id));
    }

    [Fact]
    public void PartialCopyOmitsExternalEdgesButPreservesWeightsAndParameters()
    {
        var editor = new EditorDocument(new("Weights", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(2, 3, 4, 5), new RoutingDefinition(RoutingRule.Weighted, new("a", 2), new("b", 7))),
            new SinkNodeDefinition("a"), new SinkNodeDefinition("b")), new RunSettings(20)));
        var fragment = editor.CopyNodes(["s", "b"]);
        editor.RemoveNode("b");
        var ids = editor.Paste(fragment, new(100, 200));
        var copied = (SourceNodeDefinition)editor.Current.Network.Nodes[^2];
        Assert.Equal(new SourceDefinition(2, 3, 4, 5), copied.Source);
        Assert.Equal(RoutingRule.Weighted, copied.Routing.Rule);
        Assert.Equal(new RouteDefinition(ids[1], 7), copied.Routing.Routes.Single());
        Assert.Equal(2, fragment.Nodes.Count);
        var machineOnly = ReferenceEditor().CopyNodes(["m"]);
        Assert.Empty(machineOnly.Nodes.Single().Routing.Routes);
    }

    [Fact]
    public void RepeatedPasteReservesDistinctIdsAndCanCrossProjects()
    {
        var fragment = ReferenceEditor().CopyNodes(["s", "m", "out"]);
        var editor = EditorDocument.New();
        var a = editor.Paste(fragment, new(0, 0));
        var b = editor.Paste(fragment, new(0, 100));
        Assert.Equal(6, a.Concat(b).Distinct().Count());
        Assert.Empty(editor.Validate());
        Assert.All(editor.Current.Network.Nodes.SelectMany(node => node.Routing.Routes), route =>
            Assert.Contains(editor.Current.Network.Nodes, node => node.Id == route.TargetId));
    }

    [Fact]
    public void PasteAndGroupMoveValidateAllMembersBeforeChangingAnything()
    {
        var editor = ReferenceEditor();
        var fragment = editor.CopyNodes(["s", "m"]);
        var before = editor.Current;
        Assert.Throws<ArgumentOutOfRangeException>(() => editor.Paste(fragment, new(NodePosition.MaxCoordinate, 0)));
        Assert.Same(before, editor.Current);
        Assert.False(editor.CanUndo);
        Assert.Throws<ArgumentException>(() => editor.MoveNodes(new Dictionary<string, NodePosition> { ["s"] = new(1, 1), ["missing"] = new(2, 2) }));
        Assert.Throws<ArgumentOutOfRangeException>(() => editor.MoveNodes(new Dictionary<string, NodePosition> { ["s"] = new(1, 1), ["m"] = new(double.NaN, 2) }));
        Assert.Throws<ArgumentException>(() => editor.RemoveNodes(["s", "missing"]));
        Assert.Same(before, editor.Current);
        Assert.False(editor.IsDirty);
    }

    [Fact]
    public void GroupMoveIsOneStepAndLeavesSimulationDefinitionShared()
    {
        var editor = ReferenceEditor();
        var before = editor.Current;
        editor.MoveNodes(new Dictionary<string, NodePosition> { ["s"] = new(50, 80), ["m"] = new(250, 80) });
        Assert.Same(before.Network, editor.Current.Network);
        Assert.Equal(1, editor.UndoCount);
        editor.Undo();
        Assert.Equal(before.Layout!.Positions, editor.Current.Layout!.Positions);
        editor.Redo();
        Assert.Equal(new NodePosition(250, 80), editor.Current.Layout!.Positions["m"]);
    }

    [Fact]
    public void GroupDeleteRestoresExactOrderAndIncomingAndInternalRoutes()
    {
        var editor = ReferenceEditor();
        var before = editor.Current;
        editor.RemoveNodes(["out", "m", "out"]);
        Assert.Single(editor.Current.Network.Nodes);
        Assert.Empty(editor.Current.Network.Nodes[0].Routing.Routes);
        Assert.Equal(1, editor.UndoCount);
        editor.Undo();
        Assert.Equal(before.Network.Nodes, editor.Current.Network.Nodes);
        Assert.Equal(before.Layout!.Positions, editor.Current.Layout!.Positions);
        Assert.Empty(editor.Validate());
        editor.Redo();
        Assert.Single(editor.Current.Network.Nodes);
    }

    [Fact]
    public void ScatteredLargeSelectionRestoresEveryOriginalIndex()
    {
        var nodes = Enumerable.Range(0, 5000).Select(index => (FlowNodeDefinition)new SinkNodeDefinition($"out_{index}")).ToArray();
        var editor = new EditorDocument(new("Large", new NetworkDefinition(nodes), new RunSettings(10)));
        var ids = nodes.Where((_, index) => index % 2 == 0).Select(node => node.Id).ToArray();
        editor.RemoveNodes(ids.Reverse());
        Assert.Equal(2500, editor.Current.Network.Nodes.Count);
        editor.Undo();
        Assert.Equal(nodes, editor.Current.Network.Nodes);
        var pasted = editor.Paste(editor.CopyNodes(ids), new(0, 0));
        Assert.Equal(2500, pasted.Count);
        Assert.Equal(1, editor.UndoCount);
        editor.Undo();
        Assert.Equal(nodes, editor.Current.Network.Nodes);
    }

    [Fact]
    public void EmptyAndEquivalentGroupsPreserveRedoAndCopyRejectsUnknownIds()
    {
        var editor = ReferenceEditor();
        editor.MoveNode("s", new(50, 80));
        editor.Undo();
        var before = editor.Current;
        editor.RemoveNodes([]);
        editor.MoveNodes(new Dictionary<string, NodePosition> { ["s"] = editor.Current.Layout!.Positions["s"] });
        Assert.Throws<ArgumentException>(() => editor.CopyNodes(["missing"]));
        Assert.Throws<ArgumentException>(() => editor.CopyNodes([]));
        Assert.Same(before, editor.Current);
        Assert.True(editor.CanRedo);
    }

    private static EditorDocument ReferenceEditor() => new(new("Reference", new NetworkDefinition(
        new SourceNodeDefinition("s", new SourceDefinition(0, 10, 4), RoutingDefinition.To("m")),
        new ProcessorNodeDefinition("m", new ProcessorDefinition(4), RoutingDefinition.To("out")),
        new SinkNodeDefinition("out")), new RunSettings(40), new ProjectLayout(new Dictionary<string, NodePosition>
        { ["s"] = new(10, 20), ["m"] = new(210, 20), ["out"] = new(410, 20) })));
}
