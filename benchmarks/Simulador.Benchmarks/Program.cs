using System.Diagnostics;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Text.Json;
using Simulador.Engine;

#if DEBUG
throw new InvalidOperationException("Run this benchmark in Release configuration.");
#endif

if (args is ["--soak", var seconds])
{
    EnduranceBenchmark.Run(int.Parse(seconds, System.Globalization.CultureInfo.InvariantCulture));
    return;
}
if (args is ["--indicators"])
{
    await IndicatorBenchmark.RunAsync();
    return;
}
if (args is ["--line"])
{
    ProductionLineBenchmark.Run();
    return;
}
if (args is ["--bounded"])
{
    ProductionLineBenchmark.Run(bounded: true);
    return;
}
if (args.Length != 0) throw new ArgumentException("Expected no arguments, --line, --bounded, --soak seconds, or --indicators.");

const int pendingEvents = 10_000;
const int expectedEvents = 1_000_000;
const double horizon = 100;

// Warm up the same execution path before measuring. No random numbers are used.
var warmup = CreateCalendar(pendingEvents);
warmup.RunUntil(2);
warmup = null!;
GC.Collect();
GC.WaitForPendingFinalizers();
GC.Collect();

using var process = Process.GetCurrentProcess();
process.Refresh();
var baselinePrivate = process.PrivateMemorySize64;
var baselineWorking = process.WorkingSet64;
var allocatedBeforeSetup = GC.GetAllocatedBytesForCurrentThread();
var simulation = CreateCalendar(pendingEvents);
var allocatedAfterSetup = GC.GetAllocatedBytesForCurrentThread();
var collections = Enumerable.Range(0, 3).Select(GC.CollectionCount).ToArray();
var stopwatch = Stopwatch.StartNew();
var processed = simulation.RunUntil(horizon);
stopwatch.Stop();
var allocatedAfterRun = GC.GetAllocatedBytesForCurrentThread();
process.Refresh();
if (processed != expectedEvents || simulation.PendingCount != pendingEvents || simulation.Now != horizon)
    throw new InvalidOperationException("Benchmark invariant failed.");

var result = new
{
    TimestampUtc = DateTimeOffset.UtcNow,
    Framework = RuntimeInformation.FrameworkDescription,
    OS = RuntimeInformation.OSDescription,
    Architecture = RuntimeInformation.ProcessArchitecture.ToString(),
    LogicalProcessors = Environment.ProcessorCount,
    ServerGC = GCSettings.IsServerGC,
    Configuration = "Release",
    Scenario = "B2: fixed calendar, 10000 pending events, replacement at t+1, exclusive horizon 100s",
    WarmupEvents = 20_000,
    ProcessedEvents = processed,
    PendingEvents = simulation.PendingCount,
    SimulationTimeSeconds = simulation.Now,
    ElapsedMilliseconds = stopwatch.Elapsed.TotalMilliseconds,
    EventsPerSecond = processed / stopwatch.Elapsed.TotalSeconds,
    SetupAllocatedBytes = allocatedAfterSetup - allocatedBeforeSetup,
    // Includes Stopwatch and collection-counter setup; does not claim engine-only allocations.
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

static Simulation CreateCalendar(int count)
{
    var simulation = new Simulation();
    // Reuse one delegate. The queue stores the callback and priority by value, without an event object.
    for (var i = 0; i < count; i++) simulation.Schedule(0, Repeat);
    return simulation;
}

static void Repeat(Simulation simulation) => simulation.Schedule(simulation.Now + 1, Repeat);
