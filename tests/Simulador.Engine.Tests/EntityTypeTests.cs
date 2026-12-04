using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class EntityTypeTests
{
    private static SourceNodeDefinition Source(string target, long count, params TypeShare[] types) =>
        new("entrada", new SourceDefinition(0, 1, count) { Types = types.Length == 0 ? null : types }, RoutingDefinition.To(target));

    [Fact]
    public void Without_types_every_entity_is_type_one()
    {
        var run = new NetworkRun(new NetworkDefinition(Source("salida", 5), new SinkNodeDefinition("salida")));
        run.RunUntil(100);
        var type = Assert.Single(run.GetSnapshot().Types);
        Assert.Equal(1, type.Type);
        Assert.Equal(5, type.CreatedCount);
        Assert.Equal(5, type.CompletedCount);
    }

    [Fact]
    public void A_single_share_always_assigns_that_type()
    {
        var run = new NetworkRun(new NetworkDefinition(Source("salida", 3, new TypeShare(7, 1)), new SinkNodeDefinition("salida")));
        run.RunUntil(100);
        Assert.Equal(7, Assert.Single(run.GetSnapshot().Types).Type);
    }

    [Fact]
    public void Weighted_mix_follows_the_weights_and_is_reproducible()
    {
        static IReadOnlyList<TypeStatistics> Run(int seed)
        {
            var run = new NetworkRun(new NetworkDefinition(
                Source("salida", 40_000, new TypeShare(1, 3), new TypeShare(2, 1)), new SinkNodeDefinition("salida")), seed);
            run.RunUntil(double.MaxValue);
            return run.GetSnapshot().Types;
        }
        var types = Run(5);
        Assert.Equal([1, 2], types.Select(type => type.Type));
        Assert.InRange(types[0].CompletedCount / 40_000d, 0.74, 0.76);
        Assert.Equal(types, Run(5));
        Assert.NotEqual(types, Run(6));
    }

    [Fact]
    public void Adding_types_does_not_change_arrival_or_service_draws()
    {
        static NetworkStatistics Run(params TypeShare[] types)
        {
            var run = new NetworkRun(new NetworkDefinition(
                new SourceNodeDefinition("entrada", new SourceDefinition(0, new ExponentialDistribution(1.25), long.MaxValue)
                    { Types = types.Length == 0 ? null : types }, RoutingDefinition.To("cola")),
                new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
                new ProcessorNodeDefinition("maquina", new ProcessorDefinition(new ExponentialDistribution(1)), RoutingDefinition.To("salida")),
                new SinkNodeDefinition("salida")), seed: 3);
            run.RunUntil(5_000);
            return run.GetStatistics();
        }
        Assert.Equal(Run(), Run(new TypeShare(1, 1), new TypeShare(2, 1)));
    }

    [Fact]
    public void By_type_routing_sends_each_type_to_its_destination_and_the_rest_to_the_default()
    {
        var run = new NetworkRun(new NetworkDefinition(
            Source("reparto", 3_000, new TypeShare(1, 1), new TypeShare(2, 1), new TypeShare(3, 1)),
            new QueueNodeDefinition("reparto", new QueueDefinition(), new RoutingDefinition(RoutingRule.ByType,
                new RouteDefinition("solo1", Type: 1), new RouteDefinition("solo2", Type: 2), new RouteDefinition("resto"))),
            new SinkNodeDefinition("solo1"), new SinkNodeDefinition("solo2"), new SinkNodeDefinition("resto")), seed: 9);
        run.RunUntil(double.MaxValue);
        var types = run.GetSnapshot().Types.ToDictionary(type => type.Type);
        Assert.Equal(types[1].CompletedCount, run.GetNodeSnapshot("solo1").ReceivedCount);
        Assert.Equal(types[2].CompletedCount, run.GetNodeSnapshot("solo2").ReceivedCount);
        Assert.Equal(types[3].CompletedCount, run.GetNodeSnapshot("resto").ReceivedCount);
        Assert.Equal(3_000, run.CompletedCount);
    }

    [Fact]
    public void By_type_routing_waits_for_its_own_destination()
    {
        // Type 2 goes to a machine that is busy; the queue blocks on it instead of using another route.
        var run = new NetworkRun(new NetworkDefinition(
            Source("cola", 2, new TypeShare(2, 1)),
            new QueueNodeDefinition("cola", new QueueDefinition(), new RoutingDefinition(RoutingRule.ByType,
                new RouteDefinition("lenta", Type: 2), new RouteDefinition("libre", Type: 1))),
            new ProcessorNodeDefinition("lenta", new ProcessorDefinition(10), RoutingDefinition.To("salida")),
            new ProcessorNodeDefinition("libre", new ProcessorDefinition(1), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.RunUntil(5);
        Assert.Equal(1, run.GetNodeSnapshot("cola").Content);
        Assert.Equal(0, run.GetNodeSnapshot("libre").ReceivedCount);
        run.RunUntil(100);
        Assert.Equal(2, run.GetNodeSnapshot("lenta").DepartedCount);
    }

    [Fact]
    public void A_type_without_route_faults_the_run_with_a_clear_message()
    {
        var run = new NetworkRun(new NetworkDefinition(
            Source("cola", 1, new TypeShare(4, 1)),
            new QueueNodeDefinition("cola", new QueueDefinition(), new RoutingDefinition(RoutingRule.ByType,
                new RouteDefinition("salida", Type: 1))),
            new SinkNodeDefinition("salida")));
        var error = Assert.Throws<InvalidOperationException>(() => run.RunUntil(10));
        Assert.Contains("tipo 4", error.Message);
        Assert.Contains("cola", error.Message);
        Assert.True(run.IsFaulted);
    }

    [Fact]
    public void Processor_uses_the_time_of_the_entity_type()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 100, 4) { Types = [new TypeShare(1, 1), new TypeShare(2, 1)] },
                RoutingDefinition.To("maquina")),
            new ProcessorNodeDefinition("maquina", new ProcessorDefinition(2) { TimesByType = [new TypeTime(2, 7)] },
                RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")), seed: 1);
        run.RunUntil(double.MaxValue);
        var types = run.GetSnapshot().Types;
        Assert.All(types, type => Assert.Equal(type.Type == 2 ? 7 : 2, type.MeanTimeInSystem, 9));
        Assert.Equal(4, types.Sum(type => type.CompletedCount));
    }

    [Fact]
    public void Type_statistics_split_the_global_ones()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, new ExponentialDistribution(1), long.MaxValue)
                { Types = [new TypeShare(1, 1), new TypeShare(2, 2)] }, RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
            new ProcessorNodeDefinition("maquina", new ProcessorDefinition(new UniformDistribution(0.2, 1.2)), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")), seed: 4);
        run.RunUntil(2_000);
        var snapshot = run.GetSnapshot();
        Assert.Equal(snapshot.CreatedCount, snapshot.Types.Sum(type => type.CreatedCount));
        Assert.Equal(snapshot.CompletedCount, snapshot.Types.Sum(type => type.CompletedCount));
        Assert.Equal(snapshot.Statistics.WorkInProcess, snapshot.Types.Sum(type => type.WorkInProcess));
        var weighted = snapshot.Types.Sum(type => type.MeanTimeInSystem * type.CompletedCount) / snapshot.CompletedCount;
        Assert.Equal(snapshot.Statistics.MeanCompletedTimeInSystem, weighted, 9);
        var waiting = snapshot.Types.Sum(type => type.MeanWaitingTime * type.CompletedCount) / snapshot.CompletedCount;
        Assert.Equal(snapshot.Statistics.MeanCompletedWaitingTime, waiting, 9);
    }

    [Theory]
    [MemberData(nameof(InvalidDefinitions))]
    public void Invalid_type_settings_are_rejected(NetworkDefinition definition)
    {
        Assert.ThrowsAny<ArgumentException>(definition.Validate);
    }

    public static TheoryData<NetworkDefinition> InvalidDefinitions()
    {
        static NetworkDefinition WithSource(params TypeShare[] types) => new(
            new SourceNodeDefinition("s", new SourceDefinition(0, 1, 1) { Types = types }, RoutingDefinition.To("out")),
            new SinkNodeDefinition("out"));
        static NetworkDefinition WithRouting(RoutingDefinition routing) => new(
            new SourceNodeDefinition("s", new SourceDefinition(0, 1, 1), routing),
            new SinkNodeDefinition("a"), new SinkNodeDefinition("b"));
        static NetworkDefinition WithTimes(params TypeTime[] times) => new(
            new SourceNodeDefinition("s", new SourceDefinition(0, 1, 1), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(1) { TimesByType = times }, RoutingDefinition.To("out")),
            new SinkNodeDefinition("out"));
        return
        [
            WithSource(new TypeShare(0, 1)),
            WithSource(new TypeShare(1, 1), new TypeShare(1, 2)),
            WithSource(new TypeShare(1, -1)),
            WithSource(new TypeShare(1, 0)),
            WithSource(new TypeShare(1, double.NaN)),
            WithRouting(new RoutingDefinition(RoutingRule.RoundRobin, new RouteDefinition("a", Type: 1), new RouteDefinition("b"))),
            WithRouting(new RoutingDefinition(RoutingRule.ByType, new RouteDefinition("a", Type: 1), new RouteDefinition("b", Type: 1))),
            WithRouting(new RoutingDefinition(RoutingRule.ByType, new RouteDefinition("a"), new RouteDefinition("b"))),
            WithRouting(new RoutingDefinition(RoutingRule.ByType, new RouteDefinition("a", Type: 0))),
            WithTimes(new TypeTime(0, 1)),
            WithTimes(new TypeTime(2, 1), new TypeTime(2, 3)),
            WithTimes(new TypeTime(2, new ExponentialDistribution(0)))
        ];
    }

    [Fact]
    public void Definitions_with_lists_keep_value_equality()
    {
        Assert.Equal(new SourceDefinition(0, 1, 1) { Types = [new TypeShare(1, 2)] },
            new SourceDefinition(0, 1, 1) { Types = [new TypeShare(1, 2)] });
        Assert.NotEqual(new SourceDefinition(0, 1, 1) { Types = [new TypeShare(1, 2)] }, new SourceDefinition(0, 1, 1));
        Assert.Equal(new ProcessorDefinition(1) { TimesByType = [new TypeTime(2, 3)] },
            new ProcessorDefinition(1) { TimesByType = [new TypeTime(2, 3)] });
        Assert.Equal(new ProcessorDefinition(1) { TimesByType = [] }, new ProcessorDefinition(1));
        Assert.Equal(new SourceDefinition(0, 1, 1) { Types = [] }, new SourceDefinition(0, 1, 1));
    }
}
