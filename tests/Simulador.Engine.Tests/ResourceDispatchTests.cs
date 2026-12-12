using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public class ResourceDispatchTests
{
    private static SourceNodeDefinition Source(string id, int time, int priority = 0) =>
        new("s" + id, new SourceDefinition(time, 1, 1, priority), RoutingDefinition.To(id));

    private static ProcessorNodeDefinition Machine(string id, int priority, int duration) =>
        new(id, new ProcessorDefinition(duration) { Operators = new OperatorUse("team") { Priority = priority } }, RoutingDefinition.To("out"));

    [Theory]
    [InlineData(OperatorDispatchMode.Fifo, "b")]
    [InlineData(OperatorDispatchMode.Priority, "c")]
    public void Stationary_teams_respect_dispatch_and_keep_active_work(OperatorDispatchMode rule, string next)
    {
        var run = new NetworkRun(new NetworkDefinition(Source("a", 0), Source("b", 1), Source("c", 2),
            Machine("a", 8, 5), Machine("b", 3, 2), Machine("c", -1, 2),
            new OperatorPoolNodeDefinition("team", new OperatorPoolDefinition(1) { Dispatch = rule }), new SinkNodeDefinition("out")));
        run.RunUntil(3);
        var team = Assert.Single(run.InspectResources());
        Assert.Equal(1, team.Busy);
        Assert.Equal(2, team.Waiting);
        Assert.Equal("a", team.Tasks[0].Client);
        Assert.Equal(next, team.Tasks[1].Client);
        run.RunUntil(5.1);
        Assert.True(run.GetNodeSnapshot(next).IsProcessing);
        run.RunUntil(10);
        Assert.Equal(3, run.CompletedCount);
        Assert.Empty(Assert.Single(run.InspectResources()).Tasks);
    }

    [Theory]
    [InlineData(OperatorDispatchMode.PreemptiveTasks, 1)]
    [InlineData(OperatorDispatchMode.PreemptivePriority, 0)]
    public void Redirecting_machine_walks_is_opt_in(OperatorDispatchMode mode, int urgentDone)
    {
        var run = new NetworkRun(new NetworkDefinition(Source("a", 0), Source("b", 2),
            Machine("a", 5, 2), Machine("b", -1, 1),
            new OperatorPoolNodeDefinition("team", new OperatorPoolDefinition(1, 1) { Dispatch = mode }),
            new SinkNodeDefinition("out")), positions: new Dictionary<string, PlantPoint>
            { ["team"] = new(0, 0), ["a"] = new(10, 0), ["b"] = new(2, 0) });
        run.RunUntil(3.1);
        Assert.Equal(urgentDone, run.GetNodeSnapshot("b").DepartedCount);
        Assert.Equal(0, run.GetNodeSnapshot("a").DepartedCount);
        run.RunUntil(25);
        Assert.Equal(2, run.CompletedCount);
        Assert.Equal(0, run.GetNodeSnapshot("team").Content);
    }

    [Theory]
    [InlineData(ResourceDispatch.Fifo, 0)]
    [InlineData(ResourceDispatch.Priority, 1)]
    [InlineData(ResourceDispatch.FirstFit, 1)]
    public void A_smaller_request_can_use_spare_capacity_only_under_the_selected_rule(ResourceDispatch rule, int completed)
    {
        var run = new NetworkRun(new NetworkDefinition(Source("a", 0), Source("b", 1, 3), Source("c", 2, -1),
            new AcquireNodeDefinition("a", new AcquireDefinition("r"), RoutingDefinition.To("slow")),
            new AcquireNodeDefinition("b", new AcquireDefinition("r", 2), RoutingDefinition.To("out")),
            new AcquireNodeDefinition("c", new AcquireDefinition("r"), RoutingDefinition.To("out")),
            new ProcessorNodeDefinition("slow", new ProcessorDefinition(5), RoutingDefinition.To("out")),
            new ResourceNodeDefinition("r", new ResourceDefinition(2) { Dispatch = rule }), new SinkNodeDefinition("out")));
        run.RunUntil(3);
        Assert.Equal(completed, run.CompletedCount);
        var pool = Assert.Single(run.InspectResources());
        Assert.Equal(1, pool.Busy);
        Assert.Equal(2 - completed, pool.Waiting);
        Assert.Equal(2, pool.Tasks[0].Units);
        run.RunUntil(8);
        Assert.Equal(3, run.CompletedCount);
        Assert.Equal(0, run.GetNodeSnapshot("r").Content);
    }
}
