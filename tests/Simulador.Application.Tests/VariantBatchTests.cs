using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class VariantBatchTests
{
    private static SimulationProject Line() => new SimulationProject("Línea", new NetworkDefinition(
        new SourceNodeDefinition("entrada", new SourceDefinition(0, 10, 4), RoutingDefinition.To("maquina")),
        new ProcessorNodeDefinition("maquina", new ProcessorDefinition(4), RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida")), new RunSettings(40))
    {
        Parameters = [new ModelParameter("Ciclo", "maquina", ModelParameterField.ProcessingTime)],
        Variants = [Variant("Lenta", 16), Variant("Rápida", 2)]
    };

    private static ModelScenario Variant(string name, double time) => new(name, new Dictionary<string, double> { ["Ciclo"] = time });

    [Fact]
    public async Task RunsTheBaseThenEveryVariantInOrder()
    {
        var names = new List<string>();
        var result = await VariantBatch.RunAsync(Line(), new SyncProgress(progress => names.Add(progress.Name)));
        Assert.Equal(BatchStatus.Completed, result.Status);
        Assert.Equal([ModelScenario.BaseName, "Lenta", "Rápida"], result.Items.Select(item => item.Name));
        Assert.Equal(names, result.Items.Select(item => item.Name));
        Assert.Equal(4, result.Items[0].Result.Snapshot.CompletedCount);
        Assert.Equal(2, result.Items[1].Result.Snapshot.CompletedCount);
    }

    [Fact]
    public async Task BatchResultsMatchSingleRuns()
    {
        var project = Line();
        var result = await VariantBatch.RunAsync(project);
        var single = await new ProjectRunner().RunAsync(project.Variants[0].Materialize(project));
        Assert.Equal(single.Experiment!.Summary.ThroughputPerHour.Mean, result.Items[1].Result.Experiment!.Summary.ThroughputPerHour.Mean);
    }

    [Fact]
    public async Task InvalidVariantStopsBeforeRunningAnything()
    {
        var progress = new List<string>();
        var result = await VariantBatch.RunAsync(Line() with { Variants = [Variant("Rota", -1)] },
            new SyncProgress(item => progress.Add(item.Name)));
        Assert.Equal(BatchStatus.Faulted, result.Status);
        Assert.Empty(result.Items);
        Assert.Empty(progress);
        Assert.Contains("«Rota»", result.Error);
    }

    [Fact]
    public async Task CancellationKeepsFinishedVariants()
    {
        using var cancellation = new CancellationTokenSource();
        var result = await VariantBatch.RunAsync(Line(), new SyncProgress(progress =>
        {
            if (progress.Index == 2) cancellation.Cancel();
        }), cancellation.Token);
        Assert.Equal(BatchStatus.Cancelled, result.Status);
        Assert.Equal(ModelScenario.BaseName, Assert.Single(result.Items).Name);
        Assert.Single(result.Items[0].Result.Experiment!.Replications);
    }

    private sealed class SyncProgress(Action<BatchProgress> handle) : IProgress<BatchProgress>
    {
        public void Report(BatchProgress value) => handle(value);
    }
}
