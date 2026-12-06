using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class RoutingRuleValidationTests
{
    [Fact]
    public void ByExpressionNeedsItsExpression() =>
        Assert.Throws<ArgumentException>(() => Plant(new(RoutingRule.ByExpression, new RouteDefinition("salida"))).Validate());

    [Fact]
    public void ExpressionOnlyWithByExpression() => Assert.Throws<ArgumentException>(() =>
        Plant(new(RoutingRule.RoundRobin, new RouteDefinition("salida")) { Expression = new("1") }).Validate());

    [Fact]
    public void RandomAvailableNeedsPositiveWeights() => Assert.Throws<ArgumentException>(() =>
        Plant(new(RoutingRule.RandomAvailable, new("salida", 0), new("otra", 0))).Validate());

    [Fact]
    public void OnlyQueuesMachinesAndStoragesPull()
    {
        var pull = new PullDefinition(PullRule.InputOrder);
        var route = RoutingDefinition.To("salida");
        foreach (var valid in new FlowNodeDefinition[] { new QueueNodeDefinition("nodo", new(), route),
            new ProcessorNodeDefinition("nodo", new(1), route), new StorageNodeDefinition("nodo", new(1, 1), route) })
            WithNode(valid with { Pull = pull }).Validate();
        foreach (var invalid in new FlowNodeDefinition[] { new SourceNodeDefinition("nodo", new(0, 1, 1), route),
            new SinkNodeDefinition("nodo"), new AssignNodeDefinition("nodo", new AssignDefinition(), route) })
            Assert.Contains("jalar", Assert.Throws<ArgumentException>(() => WithNode(invalid with { Pull = pull }).Validate()).Message);
    }

    [Fact]
    public void PullByExpressionNeedsAValue()
    {
        Assert.Throws<ArgumentException>(() => Plant(RoutingDefinition.To("salida"), new(PullRule.ByExpression)).Validate());
        Assert.Throws<ArgumentException>(() => Plant(RoutingDefinition.To("salida"), new(PullRule.InputOrder) { Value = new("1") }).Validate());
    }

    [Theory]
    [InlineData("pieza.peso +")]
    [InlineData("pieza.inexistente")]
    public void RoutingAndPullExpressionsAreChecked(string expression)
    {
        var send = new RoutingDefinition(RoutingRule.ByExpression, new RouteDefinition("salida")) { Expression = new(expression) };
        Assert.Contains(expression, Assert.Throws<ArgumentException>(() => Plant(send).Validate()).Message);
        var pull = new PullDefinition(PullRule.InputOrder) { Requirement = new(expression) };
        Assert.Contains(expression, Assert.Throws<ArgumentException>(() => Plant(RoutingDefinition.To("salida"), pull).Validate()).Message);
    }

    [Fact]
    public void EditingOnlyTheRoutingExpressionIsValidated()
    {
        var plant = Plant(RoutingDefinition.To("salida"));
        var queue = plant.Nodes[0];
        var route = new RoutingDefinition(RoutingRule.ByExpression, new RouteDefinition("salida")) { Expression = new("pieza.") };
        Assert.Throws<ArgumentException>(() => plant.ValidateNodeExpressions(queue with { Routing = route }));
        Assert.Throws<ArgumentException>(() => plant.ValidateNodeExpressions(queue with
        {
            Pull = new(PullRule.InputOrder) { Requirement = new("pieza.") }
        }));
    }

    private static NetworkDefinition Plant(RoutingDefinition route, PullDefinition? pull = null) =>
        WithNode(new QueueNodeDefinition("nodo", new(), route) { Pull = pull });

    private static NetworkDefinition WithNode(FlowNodeDefinition node) => new(node, new SinkNodeDefinition("salida"), new SinkNodeDefinition("otra"));
}
