using Simulador.Application.Execution;
using Simulador.Infrastructure.Projects;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class StabilityAuditTests
{
    [Theory]
    [InlineData("rc151-banco", 4, 20)]
    [InlineData("rc151-supermercado", 6, 16)]
    [InlineData("rc151-queso", 6, 17)]
    [InlineData("rc151-ensamble", 3, 12)]
    [InlineData("rc151-restaurante", 2, 12)]
    [InlineData("rc151-almacen", 2, 27)]
    [InlineData("rc151-averia", 1, 10)]
    [InlineData("rc151-calidad", 4, 4)]
    [InlineData("rc151-hospital", 3, 17)]
    [InlineData("fluidos", 16, 38)]
    public async Task Classroom_case_repeats_after_save_step_pause_and_resume(string name, int outputs, double last)
    {
        var codec = new JsonProjectCodec();
        using var source = File.OpenRead(Path.Combine(AppContext.BaseDirectory, name + ".sim.json"));
        var project = await codec.ReadAsync(source);
        var baseline = new RunSession(project);
        Assert.Equal(RunStop.Finished, await baseline.RunAsync());
        Assert.False(baseline.Latest.IsStalled);
        Assert.Equal(outputs, baseline.Latest.CompletedCount);
        Assert.Equal(0, baseline.Latest.Statistics.WorkInProcess);
        if (name == "rc151-queso")
            Assert.Equal(new double[] { 8, 9, 10, 15, 16, 17 }, baseline.Recording!.Completions.Select(c => c.Completed));
        if (name == "rc151-almacen")
        {
            var truck = baseline.Latest.Nodes.Single(x => x.Id == "carro");
            Assert.Equal(22, truck.Distance);
            Assert.Equal(4, truck.HandlingTime);
            Assert.Equal(new double[] { 13, 27 }, baseline.Recording!.Completions.Select(c => c.Completed));
        }
        Assert.Equal(last, baseline.Recording!.Completions[^1].Completed, 7);

        using var saved = new MemoryStream();
        await codec.WriteAsync(saved, project);
        saved.Position = 0;
        var replay = new RunSession(await codec.ReadAsync(saved));
        Assert.Equal(RunStop.Paused, await replay.StepAsync());
        Assert.Equal(RunStop.Paused, await replay.RunAsync(stopAt: last / 2));
        Assert.Equal(last / 2, replay.Now);
        Assert.Equal(RunStop.Finished, await replay.RunAsync());
        Assert.Equal(baseline.EventCount, replay.EventCount);
        Assert.Equal(baseline.Latest.Statistics, replay.Latest.Statistics);
        Assert.Equal(baseline.Recording.Completions.ToArray(), replay.Recording!.Completions.ToArray());

        long Received(string id) => replay.Latest.Nodes.Single(n => n.Id == id).ReceivedCount;
        if (name == "rc151-calidad")
        {
            Assert.Equal(3, Received("aceptadas"));
            Assert.Equal(1, Received("rechazadas"));
        }
        if (name == "rc151-averia") Assert.Equal(2, replay.Latest.Nodes.Single(n => n.Id == "maquina").DownTime);
        if (name == "rc151-almacen") Assert.Equal(2, replay.Latest.Nodes.Single(n => n.Id == "carro").Trips);
    }
}
