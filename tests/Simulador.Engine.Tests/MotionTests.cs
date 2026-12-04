using Simulador.Engine;
using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class MotionTests
{
    [Fact]
    public void Belt_parts_are_drawn_where_they_are_and_pile_up_behind_a_blocked_front()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 1, 3), RoutingDefinition.To("cinta")),
            new ConveyorNodeDefinition("cinta", new ConveyorDefinition(10, 1, 1), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(100), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")));
        double[] At(double time) { run.RunUntil(time); return run.GetMotion().Belts.Single(belt => belt.NodeId == "cinta").Positions.ToArray(); }
        Assert.Equal(new[] { 0.5 }, At(0.5));
        Assert.Equal(new[] { 5.5, 4.5, 3.5 }, At(5.5));
        // The machine took the first at 10; the second stops at the end and the third one spacing behind.
        Assert.Equal(new[] { 10.0, 9.0 }, At(13));
        Assert.Equal(13, run.GetMotion().Time);
    }

    [Fact]
    public void Machine_progress_follows_the_work_and_freezes_in_repair()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 1000, 1), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(10) { Breakdowns = new BreakdownDefinition(4, 3) }, RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")));
        WorkMotion? Work(double time) { run.RunUntil(time); return run.GetMotion().Work.SingleOrDefault(work => work.NodeId == "m") is { NodeId: not null } work ? work : null; }
        Assert.Equal(0.25, Work(2.5)!.Value.Progress, 9);
        Assert.False(Work(2.5)!.Value.SettingUp);
        Assert.Equal(0.4, Work(5.5)!.Value.Progress, 9); // failed at 4, in repair until 7
        Assert.Equal(0.6, Work(9)!.Value.Progress, 9);
        Assert.Null(Work(100));
    }

    [Fact]
    public void Vehicles_travel_between_centres_and_show_their_load()
    {
        var run = new NetworkRun(new NetworkDefinition(
                new SourceNodeDefinition("s", new SourceDefinition(0, 1000, 1), RoutingDefinition.To("q")),
                new QueueNodeDefinition("q", new QueueDefinition(), new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("out")) { TransporterId = "carros" }),
                new TransporterPoolNodeDefinition("carros", new TransporterPoolDefinition(1, 1, 2, 1)),
                new SinkNodeDefinition("out")),
            positions: new Dictionary<string, PlantPoint> { ["s"] = new(0, 0), ["q"] = new(0, 0), ["carros"] = new(10, 0), ["out"] = new(20, 0) });
        VehicleMotion Vehicle(double time) { run.RunUntil(time); return run.GetMotion().Vehicles.Single(); }
        Assert.Equal(new VehicleMotion("carros", 0, new PlantPoint(5, 0), Load: 0, Moving: true), Vehicle(5));
        Assert.Equal(new VehicleMotion("carros", 0, new PlantPoint(0, 0), Load: 1, Moving: false), Vehicle(11)); // loading 10–12
        Assert.Equal(new VehicleMotion("carros", 0, new PlantPoint(10, 0), Load: 1, Moving: true), Vehicle(22));
        Assert.Equal(new VehicleMotion("carros", 0, new PlantPoint(20, 0), Load: 0, Moving: false), Vehicle(40));
    }

    [Fact]
    public void Moving_the_clock_between_events_does_not_change_the_run()
    {
        static NetworkRun Create() => new(new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, new ExponentialDistribution(3), long.MaxValue), RoutingDefinition.To("cinta")),
            new ConveyorNodeDefinition("cinta", new ConveyorDefinition(6, 0.7, 1), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(new ExponentialDistribution(2.8)) { Breakdowns = new BreakdownDefinition(new ExponentialDistribution(200), 15) }, RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")), seed: 3);
        var whole = Create();
        whole.RunUntil(3000);
        var drawn = Create();
        for (var time = 0.0; time < 3000; time += 1.0 / 7)
        {
            drawn.RunUntil(time);
            _ = drawn.GetSnapshot();
            _ = drawn.GetMotion();
        }
        drawn.RunUntil(3000);
        var (a, b) = (whole.GetSnapshot(), drawn.GetSnapshot());
        Assert.Equal(whole.EventCount, drawn.EventCount);
        Assert.Equal(a.Statistics, b.Statistics);
        Assert.Equal(a.Nodes, b.Nodes);
        Assert.Equal(a.Types, b.Types);
    }
}
