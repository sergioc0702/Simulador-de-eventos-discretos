using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public class QueueReleaseTests
{
    [Fact]
    public void A_partial_batch_runs_all_stages_once_and_clears_the_deadline()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("a", new SourceDefinition(0, 1, 3), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(2) { Batch = new BatchDefinition(5, 4),
                Stages = [new ProcessingStage("Acabado", 3)] }, RoutingDefinition.To("fin")),
            new SinkNodeDefinition("fin")));
        run.RunUntil(3);
        Assert.Equal(4, run.GetNodeSnapshot("m").BatchDeadline);
        run.RunUntil(8.9);
        Assert.Null(run.GetNodeSnapshot("m").BatchDeadline);
        Assert.Equal(0, run.CompletedCount);
        run.RunUntil(9.1);
        Assert.Equal(3, run.CompletedCount);
        Assert.Equal(1, run.GetNodeSnapshot("m").BatchCount);
    }

    [Fact]
    public void A_new_arrival_cannot_replace_a_member_of_a_released_lifo_group()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 1, 4), RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(6, QueueDiscipline.Lifo) { ReleaseSize = 5, ReleaseWait = 2.5 }, RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(2), RoutingDefinition.To("fin")),
            new SinkNodeDefinition("fin")));
        run.RunUntil(2.6);
        Assert.Equal(2, run.GetNodeSnapshot("cola").ReadyToLeave);
        Assert.Equal(3, run.GetNodeSnapshot("cola").LastDepartedEntityId);
        run.RunUntil(4.6);
        Assert.Equal(2, run.GetNodeSnapshot("cola").LastDepartedEntityId);
        run.RunUntil(6.6);
        Assert.Equal(1, run.GetNodeSnapshot("cola").LastDepartedEntityId);
        run.RunUntil(11);
        Assert.Equal(4, run.CompletedCount);
    }

    [Fact]
    public void A_cycle_separates_manual_work_from_automatic_processing()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("a", new SourceDefinition(0, 1, 1), RoutingDefinition.To("m")),
            new OperatorPoolNodeDefinition("carga", new OperatorPoolDefinition(1)),
            new OperatorPoolNodeDefinition("salida", new OperatorPoolDefinition(1)),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(2) { Operators = new OperatorUse("carga"),
                Stages = [new ProcessingStage("Automático", 10) { Automatic = true },
                    new ProcessingStage("Descarga", 3) { Team = new OperatorUse("salida") }] }, RoutingDefinition.To("fin")),
            new SinkNodeDefinition("fin")));
        run.StartRecording();
        run.RunUntil(15.01);
        Assert.Equal(1, run.CompletedCount);
        Assert.Equal(5, run.GetNodeSnapshot("carga").BusyTime + run.GetNodeSnapshot("salida").BusyTime);
        Assert.Equal(new double[] { 2, 12, 15 }, run.Recording!.Activity("m").Take(3).Select(span => span.End));
    }

    [Fact]
    public void Actions_fire_at_stage_boundaries()
    {
        var m = new ProcessorNodeDefinition("m", new ProcessorDefinition(2)
        {
            Stages = [new ProcessingStage("Prueba", 4) { OnStart = "esta.valor = 1", OnFinish = "esta.valor = 2" }]
        }, RoutingDefinition.To("fin")) { Labels = [new("valor", 0)] };
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("a", new SourceDefinition(0, 1, 1), RoutingDefinition.To("m")), m,
            new SinkNodeDefinition("fin")));
        run.RunUntil(3);
        Assert.Equal(1, run.GetNodeSnapshot("m").Labels!["valor"]);
        run.RunUntil(7);
        Assert.Equal(2, run.GetNodeSnapshot("m").Labels!["valor"]);
    }

    [Fact]
    public void A_group_requires_each_origin_even_with_the_same_product()
    {
        var recipe = new AssemblyDefinition(1, new PartCount(1, 1) { Origin = "a" },
            new PartCount(1, 1) { Origin = "b" }) { KeepParts = true };
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("a", new SourceDefinition(0, 1, 2), RoutingDefinition.To("m")),
            new SourceNodeDefinition("b", new SourceDefinition(5, 2, 2), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(1) { Assembly = recipe }, RoutingDefinition.To("fin")),
            new SinkNodeDefinition("fin")));
        run.RunUntil(4);
        Assert.Equal(0, run.CompletedCount);
        run.RunUntil(6.1);
        Assert.Equal(2, run.CompletedCount);
        run.RunUntil(9);
        Assert.Equal(4, run.CompletedCount);
        Assert.Equal(0, run.ConsumedCount);
    }

    [Fact]
    public void Grouped_arrivals_obey_the_total_and_partial_last_group()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("fuente", new SourceDefinition(0, 10, 5) { Quantity = 3 }, RoutingDefinition.To("fin")),
            new SinkNodeDefinition("fin")));
        run.RunUntil(9);
        Assert.Equal(3, run.CompletedCount);
        run.RunUntil(11);
        Assert.Equal(5, run.CompletedCount);
    }

    [Fact]
    public void Stage_releases_its_own_team_after_work()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("fuente", new SourceDefinition(0, 10, 1), RoutingDefinition.To("m")),
            new OperatorPoolNodeDefinition("equipo", new OperatorPoolDefinition(2)),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(3) { Stages = [
                new ProcessingStage("Descarga", 4) { Team = new OperatorUse("equipo", 2) }
            ] }, RoutingDefinition.To("fin")),
            new SinkNodeDefinition("fin")));
        run.RunUntil(2);
        Assert.Equal(0, run.GetNodeSnapshot("equipo").Content);
        run.RunUntil(5);
        Assert.Equal(2, run.GetNodeSnapshot("equipo").Content);
        run.RunUntil(7.1);
        Assert.Equal(0, run.GetNodeSnapshot("equipo").Content);
        Assert.Equal(1, run.CompletedCount);
    }

    [Fact]
    public void Lifo_releases_three_then_a_partial_group_at_deadline()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 1, 4), RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(6, QueueDiscipline.Lifo) { ReleaseSize = 3, ReleaseWait = 5 }, RoutingDefinition.To("fin")),
            new SinkNodeDefinition("fin")));
        run.RunUntil(1.9);
        Assert.Equal(0, run.CompletedCount);
        run.RunUntil(7.9);
        Assert.Equal(3, run.CompletedCount);
        Assert.Equal(1, run.GetNodeSnapshot("cola").LastDepartedEntityId);
        run.RunUntil(8.1);
        Assert.Equal(4, run.CompletedCount);
    }
}
