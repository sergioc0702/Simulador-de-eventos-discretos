using Xunit;
using Simulador.Application.Editing;
using Simulador.Model;
using Simulador.Model.Expressions;

namespace Simulador.Application.Tests;

public sealed class LibraryReferenceTests
{
    [Fact]
    public void PasteDistinguishesTableQueriesFromNodeOwnersInsideIndicesAndAssignments()
    {
        var owner = new SinkNodeDefinition("tabla") { Labels = [new("i", 1)] };
        var machine = new ProcessorNodeDefinition("m", new ProcessorDefinition(
            new ExpressionDistribution("tabla.i + tabla.i(tabla.i; contenido(m) + 1)")), RoutingDefinition.To("tabla"))
        {
            Triggers = new([new("tabla.i = tabla.i(1; tabla.i)")], [])
        };
        var editor = new EditorDocument(new("Planta", new NetworkDefinition(owner, machine)
            .WithTables([new GlobalTable("i", [[10]])]), new()));
        var ids = editor.Paste(editor.CopyNodes(["tabla", "m"]), new(10, 10));
        var copy = Assert.IsType<ProcessorNodeDefinition>(editor.Current.Network.Nodes.Last());
        Assert.Equal($"{ids[0]}.i + tabla.i({ids[0]}.i; contenido({ids[1]}) + 1)",
            Assert.IsType<ExpressionDistribution>(copy.Processor.ProcessingTime).Text);
        Assert.Equal($"{ids[0]}.i = tabla.i(1; {ids[0]}.i)", copy.Triggers!.Enter.Single().Text);
        editor.Current.Validate();
    }

    [Fact]
    public void PastedExpressionsUseOnlyTheirOwnCellAndPreserveOtherText()
    {
        var machine = new ProcessorNodeDefinition("m", new ProcessorDefinition(new ExpressionDistribution("q.n + contenido( q )"))
        {
            TimesByType = [new TypeTime(2, new ExpressionDistribution("salidas(q) + esta.n"))]
        }, new RoutingDefinition(RoutingRule.ByAttribute, new RouteDefinition("out")
        { ConditionExpression = new("q.n > 0") }))
        {
            Labels = [new("n", 0)],
            Triggers = new([new("q.n = q.n + pieza.q")], []),
            Pull = new(PullRule.ByExpression) { Requirement = new("q.n > 0"), Value = new("q.n") }
        };
        var queue = new QueueNodeDefinition("q", new(), RoutingDefinition.To("m")) { Labels = [new("n", 1)] };
        var source = new SourceNodeDefinition("s", new SourceDefinition(0, 1, 3) { Attributes = [new("q", 1)] },
            new RoutingDefinition(RoutingRule.ByExpression, new RouteDefinition("q")) { Expression = new("q.n") });
        var editor = new EditorDocument(new("Origen", new NetworkDefinition(source, queue, machine, new SinkNodeDefinition("out")), new()));
        var ids = editor.Paste(editor.CopyNodes(["s", "q", "m", "out"]), new(20, 20));
        var copy = Assert.IsType<ProcessorNodeDefinition>(editor.Current.Network.Nodes[^2]);
        Assert.Equal($"{ids[1]}.n + contenido( {ids[1]} )", Assert.IsType<ExpressionDistribution>(copy.Processor.ProcessingTime).Text);
        Assert.Equal($"salidas({ids[1]}) + esta.n", Assert.IsType<ExpressionDistribution>(copy.Processor.TimesByType![0].Time).Text);
        Assert.Equal($"{ids[1]}.n = {ids[1]}.n + pieza.q", copy.Triggers!.Enter[0].Text);
        Assert.Equal($"{ids[1]}.n > 0", copy.Pull!.Requirement!.Text);
        Assert.Equal($"{ids[1]}.n", copy.Pull.Value!.Text);
        Assert.Equal($"{ids[1]}.n > 0", copy.Routing.Routes[0].ConditionExpression!.Text);
        Assert.Equal($"{ids[1]}.n", editor.Current.Network.Nodes[^4].Routing.Expression!.Text);
    }
}
