using Simulador.Application.Editing;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class EditorOperatorTests
{
    private static (EditorDocument Editor, string Pool, string Machine) WithPool()
    {
        var editor = EditorDocument.New();
        var source = editor.AddNode(FlowNodeKind.Source, new(0, 0));
        var machine = editor.AddNode(FlowNodeKind.Processor, new(200, 0));
        var sink = editor.AddNode(FlowNodeKind.Sink, new(400, 0));
        var pool = editor.AddNode(FlowNodeKind.Operators, new(200, 150));
        editor.Connect(source, machine);
        editor.Connect(machine, sink);
        var node = (ProcessorNodeDefinition)editor.Current.Network.Nodes.Single(n => n.Id == machine);
        editor.ReplaceNode(node with { Processor = node.Processor with { Operators = new OperatorUse(pool) } });
        return (editor, pool, machine);
    }

    private static ProcessorNodeDefinition Machine(EditorDocument editor, string id) =>
        (ProcessorNodeDefinition)editor.Current.Network.Nodes.Single(node => node.Id == id);

    [Fact]
    public void A_new_group_has_one_operator_and_the_plant_is_valid()
    {
        var (editor, pool, _) = WithPool();
        Assert.Equal("operarios_1", pool);
        Assert.Equal(new OperatorPoolDefinition(1), ((OperatorPoolNodeDefinition)editor.Current.Network.Nodes.Single(n => n.Id == pool)).Pool);
        Assert.Empty(editor.Validate());
    }

    [Fact]
    public void Groups_cannot_be_connected_with_arrows()
    {
        var (editor, pool, machine) = WithPool();
        Assert.Contains("operarios", Assert.Throws<ArgumentException>(() => editor.Connect(machine, pool)).Message);
        Assert.Throws<ArgumentException>(() => editor.Connect(pool, machine));
    }

    [Fact]
    public void Removing_a_group_frees_its_machines_and_undo_restores_both()
    {
        var (editor, pool, machine) = WithPool();
        editor.RemoveNode(pool);
        Assert.Null(Machine(editor, machine).Processor.Operators);
        Assert.Empty(editor.Validate());
        editor.Undo();
        Assert.Equal(new OperatorUse(pool), Machine(editor, machine).Processor.Operators);
    }

    [Fact]
    public void Pasted_machines_use_the_pasted_group_only_when_it_was_copied()
    {
        var (editor, pool, machine) = WithPool();
        var both = editor.Paste(editor.CopyNodes([machine, pool]), new(0, 400));
        Assert.Equal(both[1], Machine(editor, both[0]).Processor.Operators!.PoolId);
        var alone = editor.Paste(editor.CopyNodes([machine]), new(0, 600));
        Assert.Equal(pool, Machine(editor, alone[0]).Processor.Operators!.PoolId);
    }

    [Fact]
    public void Validation_explains_operator_problems_in_spanish()
    {
        var (editor, pool, machine) = WithPool();
        var node = Machine(editor, machine);
        editor.ReplaceNode(node with { Processor = node.Processor with { Operators = new OperatorUse(pool, 3) } });
        Assert.Contains(editor.Validate(), error => error.Contains("pide 3 operarios"));
        editor.ReplaceNode(node with { Processor = node.Processor with { Operators = new OperatorUse(pool, Mode: OperatorMode.Setup) } });
        Assert.Contains(editor.Validate(), error => error.Contains("solo para preparar"));
    }
}
