using Simulador.Application.Editing;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class EditorDocumentHistoryTests
{
    [Fact]
    public void AddingMovingAndRedoRestoreOrderAndPosition()
    {
        var editor = EditorDocument.New();
        Assert.False(editor.CanUndo);
        Assert.False(editor.Undo());
        var id = editor.AddNode(FlowNodeKind.Sink, new(10, 20));
        editor.MoveNode(id, new(30, 40));
        Assert.True(editor.Undo());
        Assert.Equal(new NodePosition(10, 20), editor.Current.Layout!.Positions[id]);
        Assert.True(editor.Undo());
        Assert.Empty(editor.Current.Network.Nodes);
        Assert.False(editor.IsDirty);
        Assert.True(editor.Redo());
        Assert.Equal(id, editor.Current.Network.Nodes.Single().Id);
        Assert.True(editor.Redo());
        Assert.Equal(new NodePosition(30, 40), editor.Current.Layout!.Positions[id]);
        Assert.False(editor.Redo());
    }

    [Fact]
    public void DeleteRestoresNodeIncomingRoutesWeightsAndOrder()
    {
        var source = new SourceNodeDefinition("s", new SourceDefinition(0, 1, 2),
            new RoutingDefinition(RoutingRule.Weighted, new RouteDefinition("a", 2), new RouteDefinition("b", 3)));
        var nodes = new FlowNodeDefinition[] { source, new SinkNodeDefinition("a"), new SinkNodeDefinition("b") };
        var editor = new EditorDocument(new("Test", new NetworkDefinition(nodes), new RunSettings(10)));
        var before = editor.Current;
        editor.RemoveNode("a");
        Assert.Single(editor.Current.Network.Nodes[0].Routing.Routes);
        editor.Undo();
        Assert.Equal(nodes, editor.Current.Network.Nodes);
        Assert.Equal(before.Layout!.Positions, editor.Current.Layout!.Positions);
        Assert.Same(source, editor.Current.Network.Nodes[0]);
        Assert.False(editor.IsDirty);
        editor.Redo();
        Assert.Equal(new[] { "s", "b" }, editor.Current.Network.Nodes.Select(node => node.Id));
        Assert.Equal(new RouteDefinition("b", 3), editor.Current.Network.Nodes[0].Routing.Routes.Single());
    }

    [Fact]
    public void ConnectAndPropertyChangesAreReversible()
    {
        var editor = EditorDocument.New();
        var source = editor.AddNode(FlowNodeKind.Source, new(0, 0));
        var a = editor.AddNode(FlowNodeKind.Sink, new(100, 0));
        var b = editor.AddNode(FlowNodeKind.Sink, new(200, 0));
        editor.Connect(source, a);
        editor.Connect(source, b);
        Assert.Equal(RoutingRule.RoundRobin, editor.Current.Network.Nodes[0].Routing.Rule);
        editor.Undo();
        Assert.Equal(RoutingRule.Fixed, editor.Current.Network.Nodes[0].Routing.Rule);
        Assert.Equal(a, editor.Current.Network.Nodes[0].Routing.Routes.Single().TargetId);
        editor.Redo();
        var original = (SourceNodeDefinition)editor.Current.Network.Nodes[0];
        editor.ReplaceNode(original with { Source = original.Source with { Count = 8 } });
        editor.Undo();
        Assert.Same(original, editor.Current.Network.Nodes[0]);
        editor.Redo();
        Assert.Equal(8, ((SourceNodeDefinition)editor.Current.Network.Nodes[0]).Source.Count);
    }

    [Fact]
    public void NewBranchDropsRedoAndKeepsSavedRevisionDistinct()
    {
        var editor = EditorDocument.New();
        var id = editor.AddNode(FlowNodeKind.Sink, new(0, 0));
        editor.MarkSaved(editor.Current);
        editor.MoveNode(id, new(20, 0));
        editor.Undo();
        Assert.False(editor.IsDirty);
        editor.Undo();
        Assert.True(editor.IsDirty);
        editor.AddNode(FlowNodeKind.Sink, new(10, 0));
        Assert.False(editor.CanRedo);
        Assert.True(editor.IsDirty);
    }

    [Fact]
    public void NoOpsAndErrorsKeepRedoAndSavedMarker()
    {
        var editor = EditorDocument.New();
        var id = editor.AddNode(FlowNodeKind.Sink, new(0, 0));
        editor.MoveNode(id, new(20, 0));
        editor.Undo();
        editor.MarkSaved(editor.Current);
        editor.MoveNode(id, new(0, 0));
        editor.ReplaceNode(new SinkNodeDefinition(id));
        editor.SetProject(editor.Current.Name, editor.Current.Run);
        Assert.Throws<ArgumentException>(() => editor.Connect(id, id));
        Assert.Throws<ArgumentOutOfRangeException>(() => editor.MoveNode(id, new(-1, 0)));
        Assert.True(editor.CanRedo);
        Assert.False(editor.IsDirty);
        Assert.Equal(1, editor.UndoCount);
    }

    [Fact]
    public void CapacityEvictsOldestStepAndSharesUnmodifiedNetworkForMoves()
    {
        var editor = new EditorDocument(new("Small", new NetworkDefinition(new SinkNodeDefinition("out")), new RunSettings(10)), historyCapacity: 2);
        var network = editor.Current.Network;
        editor.MoveNode("out", new(10, 10));
        editor.MoveNode("out", new(20, 20));
        editor.MoveNode("out", new(30, 30));
        Assert.Same(network, editor.Current.Network);
        Assert.Equal(2, editor.UndoCount);
        editor.Undo();
        editor.Undo();
        Assert.False(editor.Undo());
        Assert.Equal(new NodePosition(10, 10), editor.Current.Layout!.Positions["out"]);
        Assert.True(editor.IsDirty);
        editor.Redo();
        editor.Redo();
        Assert.Equal(new NodePosition(30, 30), editor.Current.Layout!.Positions["out"]);
    }

    [Fact]
    public void DefaultCapacityKeepsOnlyOneHundredSteps()
    {
        var editor = new EditorDocument(new("Bounded", new NetworkDefinition(new SinkNodeDefinition("out")), new RunSettings(10)));
        for (var i = 1; i <= 150; i++) editor.MoveNode("out", new(i, 0));
        Assert.Equal(100, editor.UndoCount);
        for (var i = 0; i < 100; i++) Assert.True(editor.Undo());
        Assert.False(editor.Undo());
        Assert.Equal(new NodePosition(50, 0), editor.Current.Layout!.Positions["out"]);
        Assert.Equal(100, editor.RedoCount);
    }

    [Fact]
    public void ProjectSettingsUndoRedoAndOldSaveCannotMarkNewRevisionClean()
    {
        var editor = EditorDocument.New();
        var saved = editor.Current;
        editor.SetProject("Edited", new RunSettings(123, 17));
        editor.MarkSaved(saved);
        Assert.True(editor.IsDirty);
        editor.Undo();
        Assert.Equal(saved.Name, editor.Current.Name);
        Assert.Equal(saved.Run, editor.Current.Run);
        Assert.False(editor.IsDirty);
        editor.Redo();
        Assert.Equal("Edited", editor.Current.Name);
        Assert.Equal(17, editor.Current.Run.Seed);
        editor.MarkSaved(editor.Current);
        editor.Undo();
        Assert.True(editor.IsDirty);
        editor.Redo();
        Assert.False(editor.IsDirty);
    }
}
