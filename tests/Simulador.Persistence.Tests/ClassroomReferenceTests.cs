using System.Globalization;
using Simulador.Engine;
using Simulador.Infrastructure.Projects;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class ClassroomReferenceTests
{
    private static async Task<NetworkRun> Execute(string name)
    {
        using var file = File.OpenRead(Path.Combine(AppContext.BaseDirectory, $"rc12-{name}.sim.json"));
        var project = await new JsonProjectCodec().ReadAsync(file);
        project.Validate();
        var run = new NetworkRun(project.Network, project.Run.Seed);
        run.StartRecording();
        run.RunUntil(project.Run.Horizon);
        return run;
    }

    private static double[] Changes(string suffix, int column, double horizon)
    {
        var times = new List<double>();
        foreach (var line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, $"flexsim-rc12{suffix}.csv")).Skip(1))
        {
            var fields = line.Split(',');
            double time = double.Parse(fields[0], CultureInfo.InvariantCulture);
            if (time >= horizon) break;
            int count = int.Parse(fields[column], CultureInfo.InvariantCulture);
            if (count == times.Count) continue;
            Assert.Equal(times.Count + 1, count);
            times.Add(time);
        }
        return times.ToArray();
    }

    [Fact]
    public async Task FlexSim_trace_matches_every_arrival_service_start_and_exit()
    {
        var run = await Execute("fila");
        Assert.Equal(101, run.CreatedCount);
        Assert.Equal(100, run.CompletedCount);
        Assert.Equal(1, run.WorkInProcess);
        var history = run.Recording!;
        Assert.Equal(Changes("", 1, run.Now), history.Passages.Where(x => x.NodeId == "cola").Select(x => x.Entered),
            (a, b) => Math.Abs(a - b) < 1e-7);
        Assert.Equal(Changes("", 2, run.Now), history.Passages.Where(x => x.NodeId == "maquina").Select(x => x.Entered),
            (a, b) => Math.Abs(a - b) < 1e-7);
        Assert.Equal(Changes("", 3, run.Now), history.Completions.Select(x => x.Completed),
            (a, b) => Math.Abs(a - b) < 1e-7);
        Assert.Equal(28.12489008452, run.GetStatistics().MeanCompletedTimeInSystem, 7);
        Assert.Equal(18.12489008452, run.GetStatistics().MeanCompletedWaitingTime, 7);
    }

    [Theory]
    [InlineData(1, "-operator", 15)]
    [InlineData(2, "-pair", 10)]
    public async Task Shared_staff_matches_FlexSim_departures(int staff, string suffix, double mean)
    {
        var run = await Execute($"equipo{staff}");
        var exits = Changes(suffix, 3, run.Now).Concat(Changes(suffix, 4, run.Now)).Order();
        Assert.Equal(exits, run.Recording!.Completions.Select(x => x.Completed));
        Assert.Equal(2, run.CompletedCount);
        Assert.Equal(mean, run.GetStatistics().MeanCompletedTimeInSystem, 7);
        Assert.Equal(20d / (25 * staff), run.GetNodeSnapshot("equipo").Utilization, 7);
    }

    [Fact]
    public async Task SimPy_carwash_matches_published_trace()
    {
        var run = await Execute("lavado");
        Assert.Equal(7, run.CreatedCount);
        Assert.Equal(1, run.WorkInProcess);
        Assert.Equal(new double[] { 300, 300, 600, 600, 900, 900 },
            run.Recording!.Completions.Select(row => row.Completed));
        Assert.Equal(150, run.GetStatistics().MeanCompletedWaitingTime, 7);
        Assert.Equal(450, run.GetStatistics().MeanCompletedTimeInSystem, 7);
        Assert.Equal(0.85, run.GetNodeSnapshot("maquina").Utilization, 7);
    }
}
