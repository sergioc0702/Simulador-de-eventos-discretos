using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class BatchTests
{
    private static NetworkDefinition QueueAndMachine(SourceDefinition source, ProcessorDefinition machine) => new(
        new SourceNodeDefinition("entrada", source, RoutingDefinition.To("cola")),
        new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
        new ProcessorNodeDefinition("maquina", machine, RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida"));

    [Fact]
    public void A_full_batch_is_processed_together_and_released_together()
    {
        // Entities at 0..5, batches of 3, 5 s per batch: 0–2 collecting, 2–7, then 7–12.
        var run = new NetworkRun(QueueAndMachine(new SourceDefinition(0, 1, 6), new ProcessorDefinition(5) { Batch = new BatchDefinition(3) }));
        run.RunUntil(1.5);
        Assert.True(run.GetNodeSnapshot("maquina").IsCollecting);
        Assert.Equal(2, run.GetNodeSnapshot("maquina").Content);
        run.RunUntil(6.9);
        Assert.Equal(0, run.CompletedCount);
        Assert.Equal(3, run.GetNodeSnapshot("maquina").Content);
        run.RunUntil(7.001);
        Assert.Equal(3, run.CompletedCount);
        run.RunUntil(12.001);
        Assert.Equal(6, run.CompletedCount);
        Assert.Equal(7, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        var machine = run.GetNodeSnapshot("maquina");
        Assert.Equal(2, machine.BatchCount);
        Assert.Equal(10, machine.BusyTime, 12);
        Assert.Equal(2, machine.CollectingTime, 9);
    }

    [Theory]
    [InlineData(1, 9)]   // one entity at 0: starts at the deadline 4, leaves at 9
    [InlineData(2, 8.5)] // entities at 0 and 1: deadline counts from the first → leave at 9
    public void Max_wait_starts_an_incomplete_batch(long count, double meanTimeInSystem)
    {
        var run = new NetworkRun(QueueAndMachine(new SourceDefinition(0, 1, count),
            new ProcessorDefinition(5) { Batch = new BatchDefinition(3, MaxWait: 4) }));
        run.RunUntil(8.999);
        Assert.Equal(0, run.CompletedCount);
        run.RunUntil(9.001);
        Assert.Equal(count, run.CompletedCount);
        Assert.Equal(meanTimeInSystem, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        Assert.Equal(1, run.GetNodeSnapshot("maquina").BatchCount);
    }

    [Fact]
    public void Remaining_entities_wait_for_their_destination_and_block_the_machine()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 0, 4), RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("lote")),
            new ProcessorNodeDefinition("lote", new ProcessorDefinition(1) { Batch = new BatchDefinition(2) }, RoutingDefinition.To("n")),
            new ProcessorNodeDefinition("n", new ProcessorDefinition(10), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.RunUntil(5);
        var batch = run.GetNodeSnapshot("lote");
        Assert.True(batch.IsBlocked);
        Assert.Equal(1, batch.Content);
        Assert.Equal(2, run.GetNodeSnapshot("cola").Content);
        run.RunUntil(11.5);
        batch = run.GetNodeSnapshot("lote");
        Assert.True(batch.IsProcessing);
        Assert.Equal(2, batch.Content);
        Assert.Equal(10, batch.BlockedTime, 12); // blocked from 1 until n frees at 11
    }

    [Fact]
    public void A_deadline_that_expires_during_a_failure_starts_the_batch_at_the_repair()
    {
        // Batch of 2 with max wait 3; failure at 2 until 7; the lone entity starts at 7, leaves at 8.
        var run = new NetworkRun(QueueAndMachine(new SourceDefinition(0, 1, 1), new ProcessorDefinition(1)
        {
            Batch = new BatchDefinition(2, MaxWait: 3), Breakdowns = new BreakdownDefinition(2, 5)
        }));
        run.RunUntil(7.999);
        Assert.Equal(0, run.CompletedCount);
        run.RunUntil(8.001);
        Assert.Equal(1, run.CompletedCount);
        var machine = run.GetNodeSnapshot("maquina");
        Assert.Equal(2, machine.CollectingTime, 12);
        Assert.Equal(5, machine.DownTime, 12);
    }

    [Fact]
    public void Machine_states_including_collection_add_up_to_the_observed_time()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, new ExponentialDistribution(1), long.MaxValue)
                { Types = [new TypeShare(1, 1), new TypeShare(2, 1)] }, RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(20), RoutingDefinition.To("horno")),
            new ProcessorNodeDefinition("horno", new ProcessorDefinition(new UniformDistribution(2, 4))
            {
                Batch = new BatchDefinition(4, MaxWait: 6),
                Setup = new SetupDefinition(0.5),
                Breakdowns = new BreakdownDefinition(new ExponentialDistribution(60), new ExponentialDistribution(4))
            }, RoutingDefinition.To("n")),
            new ProcessorNodeDefinition("n", new ProcessorDefinition(new ExponentialDistribution(0.8)), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")), seed: 33);
        run.RunUntil(20_000);
        var oven = run.GetNodeSnapshot("horno");
        Assert.True(oven.BatchCount > 1_000);
        Assert.Equal(run.Now, oven.BusyTime + oven.SetupTime + oven.CollectingTime + oven.BlockedTime + oven.IdleTime + oven.DownTime, 6);
        var created = run.CreatedCount;
        Assert.Equal(created, run.CompletedCount + run.GetStatistics().WorkInProcess);
    }

    [Fact]
    public void Invalid_batches_are_rejected_and_compare_by_value()
    {
        static NetworkDefinition With(BatchDefinition batch) =>
            QueueAndMachine(new SourceDefinition(0, 1, 1), new ProcessorDefinition(1) { Batch = batch });
        Assert.ThrowsAny<ArgumentException>(() => With(new BatchDefinition(0)).Validate());
        Assert.ThrowsAny<ArgumentException>(() => With(new BatchDefinition(2, -1)).Validate());
        Assert.ThrowsAny<ArgumentException>(() => With(new BatchDefinition(2, double.NaN)).Validate());
        Assert.Equal(new ProcessorDefinition(1) { Batch = new BatchDefinition(3, 2) }, new ProcessorDefinition(1) { Batch = new BatchDefinition(3, 2) });
        Assert.NotEqual(new ProcessorDefinition(1) { Batch = new BatchDefinition(3) }, new ProcessorDefinition(1) { Batch = new BatchDefinition(3, 2) });
    }
}
