using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class ProcessingStageTests
{
    [Fact]
    public void A_batch_only_leaves_when_its_last_stage_finishes_after_repair()
    {
        var source = new SourceNodeDefinition("source", new SourceDefinition(0, 10, 1), RoutingDefinition.To("press"));
        var second = source with { Id = "second" };
        var processor = new ProcessorDefinition(2)
        {
            Batch = new BatchDefinition(2),
            Stages = [new("Acabado", new ConstantDistribution(3))],
            Breakdowns = new BreakdownDefinition(3, 2)
        };
        var run = new NetworkRun(new NetworkDefinition(source, second,
            new ProcessorNodeDefinition("press", processor, RoutingDefinition.To("sink")), new SinkNodeDefinition("sink")));

        run.RunUntil(2.01);
        Assert.Equal(0, run.CompletedCount);
        Assert.Equal("Acabado", Assert.Single(run.GetMotion().Work).Stage);
        run.RunUntil(4);
        Assert.True(run.GetNodeSnapshot("press").IsDown);
        run.RunUntil(7);
        Assert.Equal(0, run.CompletedCount);
        run.RunUntil(7.01);
        Assert.Equal(2, run.CompletedCount);
        Assert.Equal(5, run.GetNodeSnapshot("press").BusyTime, 12);
    }
}
