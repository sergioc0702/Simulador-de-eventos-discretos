using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class IncrementAcceptanceTests
{
    [Fact]
    public void Two_operators_remain_reserved_until_repaired_machine_finishes()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("s", new(0, 1, 1), RoutingDefinition.To("m")),
            new OperatorPoolNodeDefinition("staff", new(2)),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(2)
            {
                Operators = new("staff", 2), Breakdowns = new(1, 2)
            }, RoutingDefinition.To("out")), new SinkNodeDefinition("out")));
        run.RunUntil(2);
        Assert.True(run.GetNodeSnapshot("m").IsDown);
        Assert.Equal(2, run.GetNodeSnapshot("staff").Content);
        run.RunUntil(4.5);
        Assert.Equal(1, run.CompletedCount);
        Assert.Equal(0, run.GetNodeSnapshot("staff").Content);
    }

    [Fact]
    public void Blocked_belt_feeds_assembly_when_delayed_components_arrive()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 0, 6) { Types = [new TypeShare(1, 1)] }, RoutingDefinition.To("belt")),
            new SourceNodeDefinition("parts", new SourceDefinition(20, 3, 6) { Types = [new TypeShare(2, 1)] }, RoutingDefinition.To("m")),
            new ConveyorNodeDefinition("belt", new(3, 1, 1), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(1)
            {
                Assembly = new AssemblyDefinition(3, new PartCount(1, 1), new PartCount(2, 1))
            }, RoutingDefinition.To("out")), new SinkNodeDefinition("out")));
        run.RunUntil(19);
        Assert.Equal(0, run.CompletedCount);
        Assert.True(run.GetNodeSnapshot("s").IsBlocked);
        run.RunUntil(50);
        Assert.Equal(6, run.CompletedCount);
        Assert.Equal(0, run.WorkInProcess);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(100)]
    [InlineData(500)]
    [InlineData(1000)]
    public void Serial_line_conserves_every_piece_at_both_horizons(int size)
    {
        const int count = 100;
        var nodes = new List<FlowNodeDefinition>
        {
            new SourceNodeDefinition("0", new(0, 1, count), RoutingDefinition.To("1"))
        };
        for (int i = 1; i < size - 1; i++)
            nodes.Add(new ProcessorNodeDefinition(i.ToString(), new(1), RoutingDefinition.To((i + 1).ToString())));
        nodes.Add(new SinkNodeDefinition((size - 1).ToString()));
        var run = new NetworkRun(new NetworkDefinition([.. nodes]));
        run.RunUntil(size - 2);
        Assert.Equal(0, run.CompletedCount);
        Assert.Equal(run.CreatedCount, run.WorkInProcess);
        run.RunUntil(size - 2 + count);
        Assert.Equal(count, run.CompletedCount);
        Assert.Equal(size - 2, run.GetStatistics().MeanCompletedTimeInSystem, 8);
        Assert.Equal(0, run.WorkInProcess);
        Assert.Equal(0, run.PendingEventCount);
    }

    [Theory]
    [InlineData(false, 10)]
    [InlineData(true, 20)]
    public void Fixed_process_matches_recorded_reference(bool secondStage, int duration)
    {
        var processor = new ProcessorDefinition(10);
        if (secondStage) processor = processor with { Stages = [new("Process2", new ConstantDistribution(10))] };
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("s", new(0, 30, 3), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", processor, RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")));
        run.StartRecording();
        run.RunUntil(90);
        Assert.Equal(new[] { (double)duration, 30d + duration, 60d + duration },
            run.Recording!.Completions.Select(row => row.Completed));
        Assert.Equal(duration / 30d, run.GetStatistics().MeanWorkInProcess, 8);
        Assert.Equal(duration / 30d, run.GetNodeSnapshot("m").Utilization, 8);
        Assert.Equal(3, run.CompletedCount);
        Assert.Equal(duration, run.GetStatistics().MeanCompletedTimeInSystem, 8);
    }

    [Fact]
    public void Six_arrivals_build_a_queue_before_the_server_drains_it()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("s", new(0, 5, 6), RoutingDefinition.To("q")),
            new QueueNodeDefinition("q", new(), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new(10), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")));
        run.StartRecording();
        run.RunUntil(90);
        Assert.Equal(new double[] { 10, 20, 30, 40, 50, 60 }, run.Recording!.Completions.Select(row => row.Completed));
        Assert.Equal(12.5, run.GetNodeSnapshot("q").MeanWaitingTime, 8);
        Assert.Equal(75d / 90, run.GetNodeSnapshot("q").MeanContent, 8);
        Assert.Equal(2d / 3, run.GetNodeSnapshot("m").Utilization, 8);
        Assert.Equal(22.5, run.GetStatistics().MeanCompletedTimeInSystem, 8);
        Assert.Equal(1.5, run.GetStatistics().MeanWorkInProcess, 8);
    }

    [Fact]
    public void Batch_resumes_after_shift_with_two_operators()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("s", new(0, 0, 2), RoutingDefinition.To("m")),
            new OperatorPoolNodeDefinition("staff", new(2)),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(6)
            {
                Batch = new(2), Operators = new("staff", 2),
                Shifts = new ShiftDefinition(10, [new WorkPeriod(0, 4)]) { AtEnd = ShiftEnd.Pause }
            }, RoutingDefinition.To("out")), new SinkNodeDefinition("out")));
        run.RunUntil(12);
        Assert.Equal(0, run.CompletedCount);
        run.RunUntil(13);
        Assert.Equal(2, run.CompletedCount);
        Assert.Equal(12, run.GetStatistics().MeanCompletedTimeInSystem, 8);
    }

    [Fact]
    public void Exclusive_aisle_and_single_charger_allow_all_agvs_to_finish()
    {
        var nodes = Enumerable.Range(0, 8).Select(i => (FlowNodeDefinition)new SourceNodeDefinition($"s{i}",
            new(0, 1, 1), new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("out")) { TransporterId = "agv" })).ToList();
        nodes.Add(new TransporterPoolNodeDefinition("agv", new TransporterPoolDefinition(2, 1) { Battery = new(30, 5, 30, 1) }));
        nodes.Add(new WaypointNodeDefinition("a", new RoutingDefinition(RoutingRule.RoundRobin, new RouteDefinition("b") { Exclusive = true })));
        nodes.Add(new WaypointNodeDefinition("b", new RoutingDefinition(RoutingRule.RoundRobin)));
        nodes.Add(new SinkNodeDefinition("out"));
        var run = new NetworkRun(new NetworkDefinition([.. nodes]),
            positions: nodes.ToDictionary(n => n.Id, n => new PlantPoint(n.Id is "out" or "b" ? 10 : 0, 0)));
        for (double t = .25; t < 400; t += .5)
        {
            run.RunUntil(t);
            Assert.InRange(run.GetMotion().Vehicles.Count(v => v.Position.X is > 0 and < 10), 0, 1);
            Assert.InRange(run.GetNodeSnapshot("agv").ChargingVehicles, 0, 1);
        }
        Assert.Equal(8, run.CompletedCount);
        Assert.Equal(0, run.WorkInProcess);
    }

    [Fact]
    public void One_hundred_replications_replay_with_and_without_diagnostics()
    {
        var model = new NetworkDefinition(
            new SourceNodeDefinition("s", new(0, new ExponentialDistribution(2), 300), RoutingDefinition.To("q")),
            new QueueNodeDefinition("q", new(), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new(new ExponentialDistribution(1)), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out"));
        var means = new HashSet<double>();
        for (int seed = 1; seed <= 100; seed++)
        {
            var first = new NetworkRun(model, seed: seed);
            var replay = new NetworkRun(model, seed: seed, inspectEvents: true);
            replay.StartRecording();
            replay.RecordEvents(true);
            first.RunUntil(1500);
            replay.RunUntil(1500);
            Assert.Equal(300, first.CompletedCount);
            Assert.Equal(first.CompletedCount, replay.CompletedCount);
            Assert.Equal(first.EventCount, replay.EventCount);
            var mean = first.GetStatistics().MeanCompletedTimeInSystem;
            Assert.Equal(mean, replay.GetStatistics().MeanCompletedTimeInSystem);
            means.Add(mean);
        }
        Assert.Equal(100, means.Count);
    }
}
