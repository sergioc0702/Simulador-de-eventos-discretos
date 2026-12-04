using Simulador.Application.Execution;
using Simulador.Engine;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class ExperimentTests
{
    // Arrivals at 0, 10, 20, 30; processing 4 s; horizon 40.
    private static SimulationProject Reference(RunSettings run) => new("Referencia", new NetworkDefinition(
        new SourceNodeDefinition("entrada", new SourceDefinition(0, 10, 4), RoutingDefinition.To("cola")),
        new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
        new ProcessorNodeDefinition("maquina", new ProcessorDefinition(4), RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida")), run);

    private static SimulationProject Queue(RunSettings run) => new("M/M/1", new NetworkDefinition(
        new SourceNodeDefinition("entrada", new SourceDefinition(0, new ExponentialDistribution(2), long.MaxValue), RoutingDefinition.To("cola")),
        new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
        new ProcessorNodeDefinition("maquina", new ProcessorDefinition(new ExponentialDistribution(1)), RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida")), run);

    [Fact]
    public async Task One_replication_without_warm_up_is_the_usual_run()
    {
        var project = Queue(new RunSettings(500, Seed: 7));
        var result = await new ProjectRunner().RunAsync(project);
        var direct = new NetworkRun(project.Network, 7);
        direct.RunUntil(500);
        Assert.Equal(direct.GetSnapshot().CompletedCount, result.Snapshot.CompletedCount);
        Assert.Equal(direct.GetStatistics(), result.Snapshot.Statistics);
        var replication = Assert.Single(result.Experiment!.Replications);
        Assert.Equal((1, 7), (replication.Number, replication.Seed));
        var window = replication.Window;
        Assert.Equal((0d, 500d), (window.Start, window.End));
        Assert.Equal(direct.CompletedCount, window.Completed);
        Assert.Equal(direct.GetStatistics().MeanCompletedTimeInSystem, window.MeanTimeInSystem, 9);
        Assert.Equal(direct.GetStatistics().MeanWorkInProcess, window.MeanWorkInProcess, 9);
        Assert.Equal(direct.GetNodeSnapshot("maquina").Utilization, window.Nodes.Single(node => node.Id == "maquina").Utilization, 9);
        Assert.False(result.Experiment.IsReplicated);
    }

    [Fact]
    public async Task Warm_up_measures_only_the_observed_period()
    {
        // Window 12–40: the entity of t=10 is processed 10–14 (2 s inside), then 20–24 and 30–34.
        var result = await new ProjectRunner().RunAsync(Reference(new RunSettings(40) { WarmUp = 12 }));
        Assert.Equal(ExecutionStatus.Completed, result.Status);
        var window = Assert.Single(result.Experiment!.Replications).Window;
        Assert.Equal(28, window.Length, 12);
        Assert.Equal(3, window.Completed); // leaves at 14, 24 and 34
        Assert.Equal(3 / 28d * 3600, window.ThroughputPerHour, 9);
        Assert.Equal(4, window.MeanTimeInSystem, 9);
        Assert.Equal(0, window.MeanWaitingTime, 9);
        Assert.Equal(10 / 28d, window.MeanWorkInProcess, 9);
        var machine = window.Nodes.Single(node => node.Id == "maquina");
        Assert.Equal(10 / 28d, machine.Utilization, 9);
        Assert.Equal(10 / 28d, machine.MeanContent, 9);
        Assert.Equal(3, machine.Transferred);
        Assert.Equal(3, window.Nodes.Single(node => node.Id == "salida").Transferred);
        Assert.True(double.IsNaN(window.Nodes.Single(node => node.Id == "cola").Utilization));
        var type = Assert.Single(window.Types);
        Assert.Equal((1, 2L, 3L, 0L, 0L), (type.Type, type.Created, type.Completed, type.Consumed, type.InSystem));
        Assert.Equal(4, type.MeanTimeInSystem, 9);
        Assert.True(result.Experiment.IsReplicated);
    }

    [Fact]
    public async Task The_window_measures_the_time_off_shift()
    {
        // The machine works [0, 15) of every 20 s; window 12–40 is off shift 15–20 and 35–40.
        var reference = Reference(new RunSettings(40) { WarmUp = 12 });
        var shifts = new ShiftDefinition(20, [new WorkPeriod(0, 15)]);
        var project = reference with
        {
            Network = new NetworkDefinition(reference.Network.Nodes.Select(node => node is ProcessorNodeDefinition machine
                ? machine with { Processor = machine.Processor with { Shifts = shifts } } : node).ToArray())
        };
        var result = await new ProjectRunner().RunAsync(project);
        var machine = Assert.Single(result.Experiment!.Replications).Window.Nodes.Single(node => node.Id == "maquina");
        Assert.Equal(10 / 28d, machine.OffShiftFraction, 9);
        Assert.Equal(10 / 28d, result.Experiment.Summary.Nodes.Single(node => node.Id == "maquina").OffShiftFraction.Mean, 9);
        Assert.True(double.IsNaN(result.Experiment.Replications[0].Window.Nodes.Single(node => node.Id == "cola").OffShiftFraction));
    }

    [Fact]
    public async Task A_period_without_departures_has_no_entity_means()
    {
        var result = await new ProjectRunner().RunAsync(Reference(new RunSettings(40) { WarmUp = 35 }));
        var window = Assert.Single(result.Experiment!.Replications).Window;
        Assert.Equal(0, window.Completed);
        Assert.True(double.IsNaN(window.MeanTimeInSystem));
        Assert.True(double.IsNaN(window.MeanWaitingTime));
        Assert.Equal(0, window.MeanWorkInProcess, 12);
    }

    [Fact]
    public async Task Replication_k_uses_seed_plus_k_minus_one_and_matches_a_single_run()
    {
        var experiment = (await new ProjectRunner().RunAsync(Queue(new RunSettings(300, Seed: 42) { Replications = 4 }))).Experiment!;
        Assert.Equal([1, 2, 3, 4], experiment.Replications.Select(replication => replication.Number));
        Assert.Equal([42, 43, 44, 45], experiment.Replications.Select(replication => replication.Seed));
        var single = await new ProjectRunner().RunAsync(Queue(new RunSettings(300, Seed: 44)));
        Assert.Equal(single.Snapshot.CompletedCount, experiment.Replications[2].Window.Completed);
        Assert.Equal(single.Snapshot.Statistics.MeanCompletedTimeInSystem, experiment.Replications[2].Window.MeanTimeInSystem, 9);
        Assert.NotEqual(experiment.Replications[0].Window.Completed, experiment.Replications[1].Window.Completed);
    }

    [Fact]
    public async Task Results_do_not_depend_on_scheduling()
    {
        var project = Queue(new RunSettings(400, Seed: 3) { Replications = 12, WarmUp = 50 });
        var first = (await new ProjectRunner().RunAsync(project)).Experiment!;
        var second = (await new ProjectRunner().RunAsync(project)).Experiment!;
        Assert.Equal(first.Replications.Select(r => (r.Window.Completed, r.Window.MeanTimeInSystem)),
            second.Replications.Select(r => (r.Window.Completed, r.Window.MeanTimeInSystem)));
        Assert.Equal(first.Summary.MeanTimeInSystem, second.Summary.MeanTimeInSystem);
    }

    [Fact]
    public async Task The_interval_of_a_known_queue_contains_the_theoretical_value()
    {
        // M/M/1 with arrival rate 0,5 and service rate 1: time in system 1 / (1 − 0,5) = 2 s, utilization 0,5.
        var result = await new ProjectRunner().RunAsync(Queue(new RunSettings(5_000, Seed: 11) { Replications = 20, WarmUp = 500 }));
        var summary = result.Experiment!.Summary;
        Assert.Equal(20, summary.MeanTimeInSystem.Samples);
        Assert.InRange(summary.MeanTimeInSystem.HalfWidth, 0.01, 0.2);
        Assert.InRange(2, summary.MeanTimeInSystem.Mean - summary.MeanTimeInSystem.HalfWidth, summary.MeanTimeInSystem.Mean + summary.MeanTimeInSystem.HalfWidth);
        var machine = summary.Nodes.Single(node => node.Id == "maquina");
        Assert.InRange(0.5, machine.Utilization.Mean - machine.Utilization.HalfWidth, machine.Utilization.Mean + machine.Utilization.HalfWidth);
        Assert.Equal(summary.Completed.Mean, result.Experiment.Replications.Average(r => (double)r.Window.Completed), 9);
    }

    [Fact]
    public void Estimates_use_the_student_interval()
    {
        var estimate = Estimate.Of([1, 2, 3, 4, 5]);
        Assert.Equal(3, estimate.Mean, 12);
        Assert.Equal(2.7764 * Math.Sqrt(2.5) / Math.Sqrt(5), estimate.HalfWidth, 3);
        Assert.Equal(5, estimate.Samples);
        var single = Estimate.Of([4]);
        Assert.Equal((4d, 1), (single.Mean, single.Samples));
        Assert.True(double.IsNaN(single.HalfWidth));
        var none = Estimate.Of([double.NaN]);
        Assert.Equal(0, none.Samples);
        Assert.True(double.IsNaN(none.Mean));
        Assert.Equal(12.7062, StudentT.Quantile975(1), 3);
        Assert.Equal(2.0423, StudentT.Quantile975(30), 3);
        Assert.Equal(2.0211, StudentT.Quantile975(40), 3);
        Assert.Equal(1.9623, StudentT.Quantile975(1000), 3);
    }

    [Fact]
    public async Task A_faulted_replication_names_its_number()
    {
        var project = new SimulationProject("Ciclo", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 0, 1), RoutingDefinition.To("a")),
            new QueueNodeDefinition("a", new QueueDefinition(), RoutingDefinition.To("b")),
            new QueueNodeDefinition("b", new QueueDefinition(), RoutingDefinition.To("a"))),
            new RunSettings(10, MaxTransfersAtSameTime: 10) { Replications = 3 });
        var result = await new ProjectRunner().RunAsync(project);
        Assert.Equal(ExecutionStatus.Faulted, result.Status);
        Assert.StartsWith("Réplica ", result.Error);
        Assert.True(result.Snapshot.IsFaulted);
    }

    [Fact]
    public void Invalid_run_settings_are_rejected()
    {
        Assert.ThrowsAny<ArgumentException>(() => new RunSettings(100) { WarmUp = -1 }.Validate());
        Assert.ThrowsAny<ArgumentException>(() => new RunSettings(100) { WarmUp = double.NaN }.Validate());
        Assert.ThrowsAny<ArgumentException>(() => new RunSettings(100) { WarmUp = 100 }.Validate());
        Assert.ThrowsAny<ArgumentException>(() => new RunSettings(100) { Replications = 0 }.Validate());
        Assert.ThrowsAny<ArgumentException>(() => new RunSettings(100) { Replications = RunSettings.MaxReplications + 1 }.Validate());
        new RunSettings(0).Validate();
        new RunSettings(100) { WarmUp = 99.5, Replications = RunSettings.MaxReplications }.Validate();
    }
}
