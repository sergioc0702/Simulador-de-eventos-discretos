using Simulador.Model;
using Xunit;
using Xunit.Abstractions;

namespace Simulador.Engine.Tests;

public sealed class ReferenceCasesTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(1, false, 24)]
    [InlineData(1, true, 12)]
    [InlineData(2, false, 8d / 7)]
    public void Queue_means_approach_stationary_predictions(int servers, bool fixedService, double waitMinutes)
    {
        Distribution service = fixedService ? new ConstantDistribution(360) : new ExponentialDistribution(360);
        var model = new NetworkDefinition(
            new SourceNodeDefinition("s", new(0, new ExponentialDistribution(450), long.MaxValue), RoutingDefinition.To("q")),
            new QueueNodeDefinition("q", new(), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(service) { Capacity = servers }, RoutingDefinition.To("out")),
            new SinkNodeDefinition("out"));
        const double warm = 450 * 1000, window = 450 * 10000;
        var waits = new List<double>();
        double stay = 0, length = 0, utilization = 0, rate = 0;
        const int runs = 20;
        for (int seed = 1; seed <= runs; seed++)
        {
            var run = new NetworkRun(model, seed: seed);
            run.RunUntil(warm);
            var before = run.GetStatistics();
            var count = run.CompletedCount;
            var busy = run.GetNodeSnapshot("m").BusyTime;
            var area = run.GetNodeSnapshot("q").MeanContent * warm;
            run.RunUntil(warm + window);
            var after = run.GetStatistics();
            Assert.True(after.IsValid);
            Assert.Equal(run.CreatedCount, run.CompletedCount + run.WorkInProcess);
            var exits = run.CompletedCount - count;
            double Minutes(double start, double end) => (end * run.CompletedCount - start * count) / exits / 60;
            waits.Add(Minutes(before.MeanCompletedWaitingTime, after.MeanCompletedWaitingTime));
            stay += Minutes(before.MeanCompletedTimeInSystem, after.MeanCompletedTimeInSystem) / runs;
            utilization += (run.GetNodeSnapshot("m").BusyTime - busy) / window / runs;
            length += (run.GetNodeSnapshot("q").MeanContent * run.Now - area) / window / runs;
            rate += exits * 3600 / window / runs;
        }
        var wait = waits.Average();
        var margin = 2.093 * Math.Sqrt(waits.Sum(x => Math.Pow(x - wait, 2)) / (runs * (runs - 1)));
        output.WriteLine($"Wq={wait:F5} +/- {margin:F5}, W={stay:F5}, Lq={length:F5}, U={utilization:F5}, rate={rate:F5}");
        Assert.InRange(wait / waitMinutes, .92, 1.08);
        Assert.InRange(stay / (waitMinutes + 6), .92, 1.08);
        Assert.InRange(length / (8 * waitMinutes / 60), .92, 1.08);
        Assert.InRange(utilization * servers / .8, .98, 1.02);
        Assert.InRange(rate, 7.84, 8.16);
    }
}
