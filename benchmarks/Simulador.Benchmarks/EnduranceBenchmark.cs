using System.Diagnostics;
using Simulador.Engine;
using Simulador.Model;

internal static class EnduranceBenchmark
{
    // Keep one network alive and advance it in small bursts to avoid saturating the workstation.
    public static void Run(int seconds)
    {
        if (seconds is < 1 or > 86400) throw new ArgumentOutOfRangeException(nameof(seconds));
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("s", new(0, 1, 100_000_000), RoutingDefinition.To("q")),
            new QueueNodeDefinition("q", new(5), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new(.5), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")));
        using var process = Process.GetCurrentProcess();
        var clock = Stopwatch.StartNew();
        Console.WriteLine("utc,seconds,events,completed,managed_bytes,private_bytes,working_bytes,status");
        int cycle = 0;
        while (true)
        {
            long expected = ++cycle * 1000L;
            run.RunUntil(expected);
            var elapsed = (long)clock.Elapsed.TotalSeconds;
            var valid = run.CompletedCount == expected && run.WorkInProcess == 0 && run.PendingEventCount == 1
                && run.GetStatistics().MeanCompletedTimeInSystem == .5;
            var status = !valid ? "ERROR" : elapsed >= seconds ? "OK" : "RUN";
            if (cycle == 1 || cycle % 60 == 0 || status != "RUN")
            {
                process.Refresh();
                Console.WriteLine(FormattableString.Invariant($"{DateTime.UtcNow:O},{elapsed},{run.EventCount},{run.CompletedCount},{GC.GetTotalMemory(false)},{process.PrivateMemorySize64},{process.WorkingSet64},{status}"));
                Console.Out.Flush();
            }
            if (!valid) throw new InvalidOperationException("La línea perdió la conservación o el tiempo esperado.");
            if (status == "OK") return;
            Thread.Sleep(1000);
        }
    }
}
