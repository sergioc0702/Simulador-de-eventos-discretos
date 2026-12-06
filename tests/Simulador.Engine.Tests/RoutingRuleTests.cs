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
