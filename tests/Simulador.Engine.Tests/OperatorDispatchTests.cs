using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class OperatorDispatchTests
{
    [Theory]
    [InlineData(OperatorDispatchMode.Fifo, 11, 28, 13)]
    [InlineData(OperatorDispatchMode.Priority, 11, 24, 39)]
    [InlineData(OperatorDispatchMode.PreemptivePriority, 19, 6, 21)]
    public void The_dispatch_rule_orders_pickups_and_resumes_an_interrupted_request(
        OperatorDispatchMode mode, double firstAt, double urgentAt, double queuedAt)
    {
        var run = new NetworkRun(new NetworkDefinition(
            Source("first", "first-out", 0, 5), Source("queued", "queued-out", 1, 6), Source("urgent", "urgent-out", 2, -5),
            new SinkNodeDefinition("first-out"), new SinkNodeDefinition("queued-out"), new SinkNodeDefinition("urgent-out"),
            new OperatorPoolNodeDefinition("people", new OperatorPoolDefinition(1, 1) { Dispatch = mode })),
            positions: Points(("people", 0), ("first", 10), ("first-out", 11), ("queued", 12), ("queued-out", 13),
                ("urgent", -1), ("urgent-out", -2)));

        var expected = new[] { ("first-out", firstAt), ("queued-out", queuedAt), ("urgent-out", urgentAt) }
            .OrderBy(delivery => delivery.Item2).ToArray();
        foreach (var (id, time) in expected)
        {
            run.RunUntil(time - 0.01);
            Assert.Equal(0, run.GetNodeSnapshot(id).ReceivedCount);
            run.RunUntil(time + 0.01);
            Assert.Equal(1, run.GetNodeSnapshot(id).ReceivedCount);
        }
        run.RunUntil(60);
        Assert.Equal(3, run.CompletedCount);
        Assert.Equal(0, run.GetNodeSnapshot("people").Content);
        Assert.Equal(expected[^1].Item2, run.GetNodeSnapshot("people").Distance, 12);
    }

    [Fact]
    public void A_machine_can_use_the_same_operator_for_processing_and_then_transport()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("source", new SourceDefinition(0, 1, 1), RoutingDefinition.To("press")),
            new ProcessorNodeDefinition("press", new ProcessorDefinition(3) { Operators = new OperatorUse("people") }, Carry("out")),
            new SinkNodeDefinition("out"), new OperatorPoolNodeDefinition("people", new OperatorPoolDefinition(1, 1))),
            positions: Points(("people", 0), ("press", 0), ("out", 5)));

        run.RunUntil(4);
        Assert.Equal(0, run.CompletedCount);
        Assert.Equal(0, run.GetNodeSnapshot("press").Content);
        var person = Assert.Single(run.GetMotion().Operators);
        Assert.True(person.Walking);
        Assert.Equal(new PlantPoint(1, 0), person.Position);
        run.RunUntil(8.01);
        Assert.Equal(1, run.CompletedCount);
        Assert.Equal(5, run.GetNodeSnapshot("people").Distance, 12);
    }

    [Fact]
    public void A_higher_priority_request_uses_an_idle_operator_when_a_lower_request_needs_two()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("a", new SourceDefinition(0, 1, 1), RoutingDefinition.To("busy")),
            new SourceNodeDefinition("b", new SourceDefinition(1, 1, 1), RoutingDefinition.To("waiting")),
            new ProcessorNodeDefinition("busy", new ProcessorDefinition(10) { Operators = new OperatorUse("people") }, RoutingDefinition.To("out")),
            new ProcessorNodeDefinition("waiting", new ProcessorDefinition(1) { Operators = new OperatorUse("people", 2) }, RoutingDefinition.To("out")),
            Source("urgent", "out", 2, -1), new SinkNodeDefinition("out"),
            new OperatorPoolNodeDefinition("people", new OperatorPoolDefinition(2, 1) { Dispatch = OperatorDispatchMode.Priority })),
            positions: Points(("people", 0), ("busy", 0), ("waiting", 0), ("urgent", 0), ("out", 1)));

        run.RunUntil(3.01);
        Assert.Equal(1, run.CompletedCount);
        run.RunUntil(12.01);
        Assert.Equal(3, run.CompletedCount);
    }

    [Fact]
    public void A_group_without_a_walking_speed_cannot_transport()
    {
        var definition = new NetworkDefinition(Source("source", "out", 0, 0), new SinkNodeDefinition("out"),
            new OperatorPoolNodeDefinition("people", new OperatorPoolDefinition(1)));
        Assert.Throws<ArgumentException>(() => new NetworkRun(definition));
    }

    private static SourceNodeDefinition Source(string id, string destination, double first, int priority) =>
        new(id, new SourceDefinition(first, 1, 1, priority), Carry(destination));

    private static RoutingDefinition Carry(string target) => new(RoutingRule.Fixed, new RouteDefinition(target))
    {
        TransporterId = "people"
    };

    private static Dictionary<string, PlantPoint> Points(params (string Id, double X)[] points) =>
        points.ToDictionary(point => point.Id, point => new PlantPoint(point.X, 0));
}
