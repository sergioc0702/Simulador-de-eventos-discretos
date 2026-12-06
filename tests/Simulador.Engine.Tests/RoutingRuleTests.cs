using Simulador.Model;
using Simulador.Testing;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class RoutingRuleTests
{
    [Fact]
    public void FirstAvailableUsesTheFirstFreeDestination()
    {
        var run = Machines(RoutingRule.FirstAvailable, 1, 0.5, 1);
        run.RunUntil(10);
        Assert.Equal(run.CreatedCount, run.GetNodeSnapshot("m1").ReceivedCount);
        Assert.Equal(0, run.GetNodeSnapshot("m2").ReceivedCount);

        var roundRobin = Machines(RoutingRule.RoundRobin, 1, 0.5, 1);
        roundRobin.RunUntil(10);
        Assert.InRange(Math.Abs(roundRobin.GetNodeSnapshot("m1").ReceivedCount - roundRobin.GetNodeSnapshot("m2").ReceivedCount), 0, 1);
    }

    [Fact]
    public void NoPartWaitsWhileADestinationIsFree()
    {
        var run = Machines(RoutingRule.FirstAvailable, new ExponentialDistribution(1),
            new ExponentialDistribution(2.5), new ExponentialDistribution(2.5), new ExponentialDistribution(2.5));
        var waitingEvents = 0;
        while (run.NextEventTime <= 2000 && run.Step())
        {
            if (run.GetNodeSnapshot("cola").Content == 0) continue;
            waitingEvents++;
            Assert.All(new[] { "m1", "m2", "m3" }, id => Assert.Equal(1, run.GetNodeSnapshot(id).Content));
        }
        Assert.True(waitingEvents > 0);
    }

    [Fact]
    public void FirstAvailableKeepsUsingTheFirstQueueWhileItHasRoom()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new(0, 1, 3), new(RoutingRule.FirstAvailable, new("cola1"), new("cola2"))),
            new QueueNodeDefinition("cola1", new(), RoutingDefinition.To("maquina")),
            new QueueNodeDefinition("cola2", new(), RoutingDefinition.To("maquina")),
            new ProcessorNodeDefinition("maquina", new(100), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.RunUntil(3);
        Assert.Equal(3, run.GetNodeSnapshot("cola1").ReceivedCount);
        Assert.Equal(0, run.GetNodeSnapshot("cola2").ReceivedCount);
    }

    [Fact]
    public void RandomAvailableFollowsTheWeights()
    {
        var definition = new NetworkDefinition(
            new SourceNodeDefinition("entrada", new(0, 1, 4000),
                new(RoutingRule.RandomAvailable, new("salida1", 1), new("salida2", 3))),
            new SinkNodeDefinition("salida1"), new SinkNodeDefinition("salida2"));
        var first = new NetworkRun(definition, seed: 7);
        var second = new NetworkRun(definition, seed: 7);
        first.RunUntil(4000);
        second.RunUntil(4000);
        Assert.Equal(4000, first.CompletedCount);
        Assert.InRange(first.GetNodeSnapshot("salida2").ReceivedCount / 4000.0, 0.72, 0.78);
        Assert.Equal(first.GetNodeSnapshot("salida2").ReceivedCount, second.GetNodeSnapshot("salida2").ReceivedCount);
    }

    [Fact]
    public void RandomAvailableSkipsFullDestinations()
    {
        var run = Machines(RoutingRule.RandomAvailable, 1, 100, 0.1);
        run.RunUntil(10);
        Assert.Equal(1, run.GetNodeSnapshot("m1").ReceivedCount);
        Assert.Equal(run.CreatedCount - 1, run.GetNodeSnapshot("m2").ReceivedCount);
    }

    [Fact]
    public void RandomAvailableNeverUsesAConnectionWithZeroWeight()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new(0, 1, 3), new(RoutingRule.RandomAvailable, new("salida1", 0), new("salida2", 1))),
            new SinkNodeDefinition("salida1"), new SinkNodeDefinition("salida2")));
        run.RunUntil(3);
        Assert.Equal(3, run.GetNodeSnapshot("salida2").ReceivedCount);
        Assert.Equal(0, run.GetNodeSnapshot("salida1").ReceivedCount);
    }

    [Fact]
    public void ExistingRulesKeepTheirResults()
    {
        // The reference line uses the default seed, 42.
        var run = new ProductionLineRun(new(new(0, 10, 4), new(), new(4), new()));
        run.RunUntil(40);
        var snapshot = run.GetSnapshot();
        Assert.Equal(4, snapshot.CompletedCount);
        Assert.Equal(4, snapshot.MeanCompletedTimeInSystem);
    }

    [Fact]
    public void ByExpressionSendsEachTypeToItsConnection()
    {
        var first = new SinkNodeDefinition("salida1") { Labels = [new("tipo_incorrecto", 0)],
            Triggers = new([new("esta.tipo_incorrecto = esta.tipo_incorrecto + (pieza.tipo != 1)")], []) };
        var second = new SinkNodeDefinition("salida2") { Labels = [new("tipo_incorrecto", 0)],
            Triggers = new([new("esta.tipo_incorrecto = esta.tipo_incorrecto + (pieza.tipo != 2)")], []) };
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new(0, 1, 100) { Types = [new(1, 1), new(2, 1)] }, ByExpression("pieza.tipo", first.Id, second.Id)),
            first, second));
        run.RunUntil(100);
        Assert.Equal(100, run.CompletedCount);
        foreach (var sink in new[] { first, second })
        {
            var snapshot = run.GetNodeSnapshot(sink.Id);
            Assert.True(snapshot.ReceivedCount > 0);
            Assert.Equal(0d, snapshot.Labels!["tipo_incorrecto"]);
        }
    }

    [Fact]
    public void ByExpressionKeepsTheChoiceWhileBlocked()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("inicial", new(0, 1, 1), RoutingDefinition.To("m1")),
            new SourceNodeDefinition("entrada", new(3, 1, 1), ByExpression("si(tiempo < 5; 1; 2)", "m1", "m2")),
            new ProcessorNodeDefinition("m1", new(8), RoutingDefinition.To("salida")),
            new ProcessorNodeDefinition("m2", new(1), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.RunUntil(7);
        Assert.Equal(1, run.GetNodeSnapshot("entrada").Content);
        Assert.Equal(8, run.NextEventTime);
        Assert.True(run.Step());
        Assert.Equal(2, run.GetNodeSnapshot("m1").ReceivedCount);
        Assert.Equal(0, run.GetNodeSnapshot("m2").ReceivedCount);
    }

    [Theory]
    [InlineData("3")]
    [InlineData("1,5")]
    public void ByExpressionOutOfRangeStopsTheRun(string text)
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new(0, 1, 1), ByExpression(text, "primera", "segunda")),
            new SinkNodeDefinition("primera"), new SinkNodeDefinition("segunda")));
        var error = Assert.Throws<InvalidOperationException>(() => run.RunUntil(1));
        Assert.True(run.IsFaulted);
        Assert.Contains("debe ser un número de conexión entero entre 1 y 2", error.Message);
    }

    private static RoutingDefinition ByExpression(string text, params string[] targets) =>
        new(RoutingRule.ByExpression, targets.Select(id => new RouteDefinition(id)).ToArray()) { Expression = new(text) };

    private static NetworkRun Machines(RoutingRule rule, Distribution arrivals, params Distribution[] processing)
    {
        var machines = processing.Select((time, index) =>
            new ProcessorNodeDefinition($"m{index + 1}", new(time), RoutingDefinition.To("salida"))).ToArray();
        var routes = machines.Select(machine => new RouteDefinition(machine.Id)).ToArray();
        return new NetworkRun(new NetworkDefinition(
            [new SourceNodeDefinition("entrada", new(0, arrivals, 10_000), RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new(), new(rule, routes)), .. machines, new SinkNodeDefinition("salida")]));
    }
}
