using Simulador.Application.Editing;
using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class ModelParameterTests
{
    [Fact]
    public async Task NamedProcessTimeChangesTheRunAndUndoRestoresTheOriginalValue()
    {
        var editor = EditorDocument.New();
        var source = editor.AddNode(FlowNodeKind.Source, new(1, 1));
        var machine = editor.AddNode(FlowNodeKind.Processor, new(5, 1));
        var sink = editor.AddNode(FlowNodeKind.Sink, new(9, 1));
        editor.Connect(source, machine);
        editor.Connect(machine, sink);
        editor.ExposeParameter("ciclo", machine, ModelParameterField.ProcessingTime);
        var original = Assert.IsType<ProcessorNodeDefinition>(editor.Current.Network.Nodes[1]);

        editor.SetParameterValue("ciclo", 8);
        Assert.Equal(8, editor.Current.GetParameterValue("ciclo"));
        var result = await new ProjectRunner().RunAsync(editor.Current);
        Assert.Equal(8, result.Snapshot.Statistics.MeanCompletedTimeInSystem);

        Assert.True(editor.Undo());
        Assert.Same(original, editor.Current.Network.Nodes[1]);
        Assert.True(editor.Redo());
        Assert.Equal(8, editor.Current.GetParameterValue("ciclo"));
    }

    [Fact]
    public void InvalidValuesAndDuplicateBindingsDoNotChangeTheProject()
    {
        var editor = EditorDocument.New();
        var operators = editor.AddNode(FlowNodeKind.Operators, new(1, 1));
        var belt = editor.AddNode(FlowNodeKind.Conveyor, new(6, 1));
        editor.ExposeParameter("personal", operators, ModelParameterField.OperatorCount);
        editor.ExposeParameter("velocidad", belt, ModelParameterField.ConveyorSpeed);
        var before = editor.Current;

        Assert.ThrowsAny<ArgumentException>(() => editor.SetParameterValue("personal", 2.5));
        Assert.ThrowsAny<ArgumentException>(() => editor.SetParameterValue("velocidad", 0));
        Assert.ThrowsAny<ArgumentException>(() => editor.ExposeParameter("otro", belt, ModelParameterField.ConveyorSpeed));
        Assert.Same(before, editor.Current);

        editor.SetParameterValue("personal", 4);
        editor.SetParameterValue("velocidad", 1.25);
        Assert.Equal(4, Assert.IsType<OperatorPoolNodeDefinition>(editor.Current.Network.Nodes[0]).Pool.Count);
        Assert.Equal(1.25, Assert.IsType<ConveyorNodeDefinition>(editor.Current.Network.Nodes[1]).Conveyor.Speed);
    }

    [Fact]
    public void DirectEditsUpdateTheNamedValueAndDeletingTheNodeRemovesItsBinding()
    {
        var editor = EditorDocument.New();
        var machine = editor.AddNode(FlowNodeKind.Processor, new(1, 1));
        editor.ExposeParameter("ciclo", machine, ModelParameterField.ProcessingTime);
        var original = Assert.IsType<ProcessorNodeDefinition>(editor.Current.Network.Nodes[0]);
        editor.ReplaceNode(original with { Processor = new ProcessorDefinition(12) });
        Assert.Equal(12, editor.Current.GetParameterValue("ciclo"));
        Assert.ThrowsAny<ArgumentException>(() => editor.ReplaceNode(original with
        {
            Processor = new ProcessorDefinition(new UniformDistribution(2, 4))
        }));

        editor.RemoveNode(machine);
        Assert.Empty(editor.Current.Parameters);
        Assert.True(editor.Undo());
        Assert.Equal(12, editor.Current.GetParameterValue("ciclo"));
        Assert.True(editor.Redo());
        Assert.Empty(editor.Current.Parameters);
    }
}
