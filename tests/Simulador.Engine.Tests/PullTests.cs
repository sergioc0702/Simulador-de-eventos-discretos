using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class PullTests
{
    [Fact]
    public void HighestPriorityPullsTheUrgentPartsFirst()
    {
        Assert.Equal((1L, 5L), Completions(PullRule.HighestPriority));
        Assert.NotEqual((1L, 5L), Completions(null));
    }

    [Fact]
    public void InputOrderPullsFromTheFirstInput() => Assert.Equal((5L, 1L), Completions(PullRule.InputOrder));

    [Fact]
    public void LongestWaitingPullsTheOldestBlockedInput()
    {
        var run = TwoFinishingMachines(new(PullRule.LongestWaiting), oldestFirst: false);
        run.RunUntil(3.1);
        Assert.Equal(1, run.GetNodeSnapshot("vieja").DepartedCount);
        Assert.Equal(0, run.GetNodeSnapshot("joven").DepartedCount);
    }

    [Fact]
    public void ByExpressionPullsTheLargestValue()
    {
        var run = TwoFinishingMachines(new(PullRule.ByExpression) { Value = new("pieza.peso") }, oldestFirst: true);
        run.RunUntil(3.1);
        Assert.Equal(0, run.GetNodeSnapshot("vieja").DepartedCount);
        Assert.Equal(1, run.GetNodeSnapshot("joven").DepartedCount);
    }

    [Fact]
    public void RequirementLeavesOtherPartsOut()
    {
        var run = new NetworkRun(new NetworkDefinition(
            Parts("entrada", "cola", 1, 3, interval: 1),
            new QueueNodeDefinition("cola", new(), new(RoutingRule.FirstAvailable, new("maquina"), new("alternativa"))),
            Machine(new(PullRule.InputOrder) { Requirement = new("pieza.tipo = 2") }),
            new ProcessorNodeDefinition("alternativa", new(0.5), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.RunUntil(10);
        Assert.Equal(0, run.GetNodeSnapshot("maquina").ReceivedCount);
        Assert.Equal(3, run.GetNodeSnapshot("alternativa").ReceivedCount);
    }

    [Fact]
    public void FreeRoomTakesTheArrivingPartAtOnce()
    {
        var run = new NetworkRun(new NetworkDefinition(Parts("entrada", "maquina", 1, 1, first: 2),
            Machine(new(PullRule.InputOrder)), new SinkNodeDefinition("salida")));
        Assert.True(run.Step());
        Assert.Equal(2, run.Now);
        Assert.Equal(1, run.GetNodeSnapshot("maquina").ReceivedCount);
    }

    [Fact]
    public void WinnerThatCannotLeaveGivesWayToTheNext()
    {
        var run = new NetworkRun(new NetworkDefinition(
            Parts("inicio", "maquina", 1, 1),
            Parts("urgente", "espera", 2, 1, first: 1),
            Parts("normal", "cola", 1, 1, first: 1),
            new WaitNodeDefinition("espera", new(WaitRule.Batch, 2), RoutingDefinition.To("maquina")),
            new QueueNodeDefinition("cola", new(), RoutingDefinition.To("maquina")),
            Machine(new(PullRule.HighestPriority), service: 3), new SinkNodeDefinition("salida")) { Types = Types });
        run.RunUntil(3.1);
        Assert.Equal(1, run.GetNodeSnapshot("espera").Content);
        Assert.Equal(1, run.GetNodeSnapshot("cola").DepartedCount);
        Assert.Equal(2, run.GetNodeSnapshot("maquina").ReceivedCount);
    }

    [Fact]
    public void PullWithTransporterReservesOnce()
    {
        var network = new NetworkDefinition(
            Parts("inicio", "maquina", 1, 1),
            Parts("normal", "cola1", 1, 1, first: 1),
            Parts("urgente", "cola2", 2, 1, first: 1),
            new QueueNodeDefinition("cola1", new(), RoutingDefinition.To("maquina")),
            new QueueNodeDefinition("cola2", new(), new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("maquina")) { TransporterId = "carros" }),
            new TransporterPoolNodeDefinition("carros", new(1, 1)),
            Machine(new(PullRule.HighestPriority), service: 3), new SinkNodeDefinition("salida")) { Types = Types };
        var run = new NetworkRun(network, positions: new Dictionary<string, PlantPoint>
        {
            ["cola2"] = new(0, 0), ["carros"] = new(0, 0), ["maquina"] = new(5, 0)
        });
        var machine = run.ExpressionNode("maquina");
        run.RunUntil(3.1);
        Assert.Equal(1, machine.Reserved);
        Assert.Equal(1, run.GetNodeSnapshot("cola1").Content);
        while (run.Step()) Assert.InRange(machine.Content + machine.Reserved, 0, 1);
        Assert.Equal(3, run.CompletedCount);
        Assert.Equal(0, machine.Reserved);
    }

    [Fact]
    public void ReservedPartIsDeliveredAfterThePullRequirementChanges()
    {
        var route = new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("maquina")) { TransporterId = "carros" };
        var network = new NetworkDefinition(
            Parts("entrada", "cola", 1, 1),
            new QueueNodeDefinition("cola", new(), route),
            new TransporterPoolNodeDefinition("carros", new(1, 1)),
            Machine(new(PullRule.InputOrder) { Requirement = new("tiempo < 2") }),
            new SinkNodeDefinition("salida"));
        var run = new NetworkRun(network, positions: new Dictionary<string, PlantPoint>
        {
            ["cola"] = new(0, 0), ["carros"] = new(0, 0), ["maquina"] = new(5, 0)
        });

        run.RunUntil(1);
        Assert.Equal(1, run.ExpressionNode("maquina").Reserved);
        run.RunUntil(10);
        Assert.Equal(1, run.CompletedCount);
        Assert.Equal(0, run.ExpressionNode("maquina").Reserved);
    }

    [Fact]
    public void PullNotificationLetsABlockedOriginUseAnotherAvailableDestination()
    {
        var run = new NetworkRun(new NetworkDefinition(
            Parts("inicio", "ocupada", 1, 1),
            Parts("entrada", "cola", 1, 1, first: 1),
            new QueueNodeDefinition("cola", new(), new(RoutingRule.FirstAvailable, new("alternativa"), new("ocupada"))),
            new ProcessorNodeDefinition("alternativa", new(1), RoutingDefinition.To("salida"))
            {
                Pull = new(PullRule.InputOrder) { Requirement = new("tiempo >= 2") }
            },
            new ProcessorNodeDefinition("ocupada", new(3), RoutingDefinition.To("salida"))
            {
                Pull = new(PullRule.InputOrder)
            },
            new SinkNodeDefinition("salida")));

        run.RunUntil(2);
        Assert.Equal(1, run.GetNodeSnapshot("cola").Content);
        run.RunUntil(5);
        Assert.Equal(1, run.GetNodeSnapshot("alternativa").ReceivedCount);
        Assert.Equal(2, run.CompletedCount);
    }

    [Fact]
    public void SameSeedSameOrder()
    {
        Assert.Equal(Order(), Order());
        static long?[] Order()
        {
            var run = new NetworkRun(TwoQueues(PullRule.HighestPriority), seed: 11);
            var result = new List<long?>();
            while (run.Step()) result.Add(run.GetNodeSnapshot("maquina").LastReceivedEntityId);
            return result.ToArray();
        }
    }

    private static (long, long) Completions(PullRule? rule)
    {
        var run = new NetworkRun(TwoQueues(rule));
        run.RunUntil(6.5);
        var types = run.GetSnapshot().Types;
        return (types[0].CompletedCount, types[1].CompletedCount);
    }

    private static NetworkDefinition TwoQueues(PullRule? rule) => new(
        Parts("entrada1", "cola1", 1, 5), Parts("entrada2", "cola2", 2, 5),
        new QueueNodeDefinition("cola1", new(), RoutingDefinition.To("maquina")),
        new QueueNodeDefinition("cola2", new(), RoutingDefinition.To("maquina")),
        Machine(rule is { } value ? new(value) : null), new SinkNodeDefinition("salida")) { Types = Types };

    private static NetworkRun TwoFinishingMachines(PullDefinition pull, bool oldestFirst)
    {
        var old = new ProcessorNodeDefinition("vieja", new(1), RoutingDefinition.To("maquina"));
        var young = new ProcessorNodeDefinition("joven", new(2), RoutingDefinition.To("maquina"));
        return new NetworkRun(new NetworkDefinition(
            Parts("inicio", "maquina", 1, 1), Parts("parte1", old.Id, 1, 1, weight: 2), Parts("parte2", young.Id, 2, 1, weight: 9),
            oldestFirst ? old : young, oldestFirst ? young : old, Machine(pull, service: 3), new SinkNodeDefinition("salida")) { Types = Types });
    }

    private static ProcessorNodeDefinition Machine(PullDefinition? pull, double service = 1) =>
        new("maquina", new(service), RoutingDefinition.To("salida")) { Pull = pull };

    private static SourceNodeDefinition Parts(string id, string target, int type, long count, double first = 0,
        double interval = 0, double weight = 0) => new(id, new(first, interval, count)
        {
            Types = [new(type, 1)], Attributes = [new("peso", weight)]
        }, RoutingDefinition.To(target));

    private static EntityTypeDefinition[] Types => [new(1, "Normal") { Priority = 5 }, new(2, "Urgente") { Priority = 1 }];
}
