using System.Diagnostics;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Text.Json;
using Simulador.Engine;
using Simulador.Model;

internal static class ProductionLineBenchmark
{
    public static void Run()
    {
        const long count = 1_000_000;
        Warmup();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        using var process = Process.GetCurrentProcess();
        process.Refresh();
        var baselinePrivate = process.PrivateMemorySize64;
        var baselineWorking = process.WorkingSet64;
        var allocatedBeforeSetup = GC.GetAllocatedBytesForCurrentThread();
        var line = CreateLine(count);
        var allocatedAfterSetup = GC.GetAllocatedBytesForCurrentThread();
        var collections = Enumerable.Range(0, 3).Select(GC.CollectionCount).ToArray();
        var stopwatch = Stopwatch.StartNew();
        var events = line.RunUntil(count);
        stopwatch.Stop();
        var allocatedAfterRun = GC.GetAllocatedBytesForCurrentThread();
        process.Refresh();
        var state = line.GetSnapshot();
        if (state.CreatedCount != count || state.CompletedCount != count || state.InServiceCount != 0 ||
            state.WaitingCount != 0 || events != count * 2 || line.PendingEventCount != 0 ||
            state.MeanCompletedWaitingTime != 0 || state.MeanCompletedTimeInSystem != 0.5 ||
            state.Utilization != 0.5)
            throw new InvalidOperationException("Production line benchmark invariant failed.");

        var result = new
        {
            TimestampUtc = DateTimeOffset.UtcNow,
            Framework = RuntimeInformation.FrameworkDescription,
            OS = RuntimeInformation.OSDescription,
            Architecture = RuntimeInformation.ProcessArchitecture.ToString(),
            LogicalProcessors = Environment.ProcessorCount,
            ServerGC = GCSettings.IsServerGC,
            Configuration = "Release",
            Scenario = "L1: 1M entities, arrival every 1s, service 0.5s, exclusive horizon 1M seconds",
            WarmupEvents = 20_000,
            ProcessedEvents = events,
            CompletedEntities = state.CompletedCount,
            PendingEvents = line.PendingEventCount,
            SimulationTimeSeconds = line.Now,
            ElapsedMilliseconds = stopwatch.Elapsed.TotalMilliseconds,
            EventsPerSecond = events / stopwatch.Elapsed.TotalSeconds,
            SetupAllocatedBytes = allocatedAfterSetup - allocatedBeforeSetup,
            MeasuredPhaseAllocatedBytes = allocatedAfterRun - allocatedAfterSetup,
            BaselinePrivateBytes = baselinePrivate,
            FinalPrivateBytes = process.PrivateMemorySize64,
            BaselineWorkingSetBytes = baselineWorking,
            FinalWorkingSetBytes = process.WorkingSet64,
            ProcessLifetimePeakWorkingSetBytes = process.PeakWorkingSet64,
            Gen0Collections = GC.CollectionCount(0) - collections[0],
            Gen1Collections = GC.CollectionCount(1) - collections[1],
            Gen2Collections = GC.CollectionCount(2) - collections[2]
        };
        Console.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static ProductionLineRun CreateLine(long count) => new(new ProductionLineDefinition(
        new SourceDefinition(0, 1, count), new QueueDefinition(),
        new ProcessorDefinition(0.5), new SinkDefinition()));

    private static void Warmup() => CreateLine(10_000).RunUntil(10_000);
}
