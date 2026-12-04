using System.Diagnostics;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Text.Json;
using Simulador.Engine;
using Simulador.Model;
using Simulador.Testing;

internal static class ProductionLineBenchmark
{
    public static void Run(bool bounded = false)
    {
        const long count = 1_000_000;
        Warmup(bounded);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        using var process = Process.GetCurrentProcess();
        process.Refresh();
        var baselinePrivate = process.PrivateMemorySize64;
        var baselineWorking = process.WorkingSet64;
        var allocatedBeforeSetup = GC.GetAllocatedBytesForCurrentThread();
        var line = CreateLine(count, bounded);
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
            Math.Abs(state.MeanCompletedWaitingTime - (bounded ? 0.5 - 0.5 / count : 0)) > 1e-10 ||
            Math.Abs(state.MeanCompletedTimeInSystem - (bounded ? 1.5 - 1.5 / count : 0.5)) > 1e-10 ||
            state.Utilization != 0.5 || !state.StatisticsAreValid || state.Throughput != 1 ||
            state.IdleTime != count * 0.5 || state.MaxWaitingCount != 1 ||
            state.MaxWorkInProcess != (bounded ? 3 : 1) ||
            Math.Abs(state.MeanWorkInProcess - (bounded ? 1.5 - 1.5 / count : 0.5)) > 1e-9 ||
            Math.Abs(state.MeanWaitingCount - (bounded ? 0.5 - 0.5 / count : 0)) > 1e-9)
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
            Scenario = bounded
                ? "BL1: 1M entities, source paused on blockage, queue capacity1, arrival0s, service0.5s, horizon1M seconds"
                : "L1: 1M entities, arrival every 1s, service 0.5s, exclusive horizon 1M seconds",
            WarmupEvents = 20_000,
            ProcessedEvents = events,
            CompletedEntities = state.CompletedCount,
            PendingEvents = line.PendingEventCount,
            SimulationTimeSeconds = line.Now,
            state.MeanWorkInProcess,
            state.MaxWorkInProcess,
            state.MeanWaitingCount,
            state.MaxWaitingCount,
            state.Throughput,
            state.IdleTime,
            state.SourceBlockedTime,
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

    private static ProductionLineRun CreateLine(long count, bool bounded) => new(new ProductionLineDefinition(
        new SourceDefinition(0, bounded ? 0 : 1, count), new QueueDefinition(bounded ? 1 : null),
        new ProcessorDefinition(0.5), new SinkDefinition()));

    private static void Warmup(bool bounded) => CreateLine(10_000, bounded).RunUntil(10_000);
}
