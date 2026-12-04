using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class StochasticNetworkTests
{
    private static NetworkDefinition SingleServer(Distribution interarrival, Distribution service, long count = long.MaxValue) => new(
        new SourceNodeDefinition("llegadas", new SourceDefinition(0, interarrival, count), RoutingDefinition.To("cola")),
        new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("servidor")),
        new ProcessorNodeDefinition("servidor", new ProcessorDefinition(service), RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida"));

    [Fact]
    public void MM1_queue_matches_theory_over_a_long_horizon()
    {
        // λ = 0.8, μ = 1 → ρ = 0.8, W = 1/(μ−λ) = 5, Lq = ρ²/(1−ρ) = 3.2.
        // About 400 000 customers. With ρ = 0.8 the relative standard error of W from one run is a
        // few percent (strong autocorrelation), so ±10 % on W/Lq and ±0.02 on ρ are deliberate.
        var run = new NetworkRun(SingleServer(new ExponentialDistribution(1.25), new ExponentialDistribution(1)), seed: 2026);
        run.RunUntil(500_000);
        var server = run.GetNodeSnapshot("servidor");
        var queue = run.GetNodeSnapshot("cola");
        var statistics = run.GetStatistics();
        Assert.InRange(server.Utilization, 0.78, 0.82);
        Assert.InRange(statistics.MeanCompletedTimeInSystem, 4.5, 5.5);
        Assert.InRange(queue.MeanContent, 2.88, 3.52);
        Assert.InRange(run.CompletedCount / run.Now, 0.79, 0.81);
    }

    [Fact]
    public void Same_seed_reproduces_and_another_seed_differs()
    {
        static NetworkStatistics Run(int seed)
        {
            var run = new NetworkRun(SingleServer(new ExponentialDistribution(1.25),
                new TriangularDistribution(0.5, 1, 1.5)), seed);
            run.RunUntil(10_000);
            return run.GetStatistics();
        }
        Assert.Equal(Run(7), Run(7));
        Assert.NotEqual(Run(7), Run(8));
    }

    [Fact]
    public void Changing_service_times_does_not_change_arrivals()
    {
        // Arrivals and service draw from separate streams: with an unlimited queue the source is
        // never blocked, so every scenario sees the same arrival times (common random numbers).
        static long[] ArrivalsPerWindow(Distribution service)
        {
            var run = new NetworkRun(SingleServer(new ExponentialDistribution(2), service), seed: 11);
            var created = new long[20];
            for (var i = 0; i < created.Length; i++)
            {
                run.RunUntil((i + 1) * 50);
                created[i] = run.CreatedCount;
            }
            return created;
        }
        var baseline = ArrivalsPerWindow(new ExponentialDistribution(1));
        Assert.Equal(baseline, ArrivalsPerWindow(new UniformDistribution(0.5, 1.5)));
        Assert.Equal(baseline, ArrivalsPerWindow(1.0));
    }

    [Fact]
    public void Constant_distributions_keep_the_reference_line_results()
    {
        var run = new NetworkRun(SingleServer(new ConstantDistribution(10), new ConstantDistribution(4), 4));
        Assert.Equal(8, run.RunUntil(40));
        var statistics = run.GetStatistics();
        Assert.Equal(4, run.CompletedCount);
        Assert.Equal(4, statistics.MeanCompletedTimeInSystem);
        Assert.Equal(0.4, run.GetNodeSnapshot("servidor").Utilization);
    }

    [Fact]
    public void Tiny_sampled_delay_at_a_large_clock_does_not_fault_the_run()
    {
        // At t = 1e12 a delay below ~1e-4 s cannot advance a double clock. A sampled delay is then
        // treated as zero instead of faulting the run; constant delays keep their protection.
        var definition = new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(1e12, new UniformDistribution(0, 1e-9), 50), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out"));
        var run = new NetworkRun(definition);
        run.RunUntil(2e12);
        Assert.False(run.IsFaulted);
        Assert.Equal(50, run.CompletedCount);
    }
}
