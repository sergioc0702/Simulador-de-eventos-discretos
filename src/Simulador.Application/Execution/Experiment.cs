using Simulador.Engine;
using Simulador.Model;

namespace Simulador.Application.Execution;

/// <summary>Mean of the replications where a measure exists, with the 95 % Student half-width.</summary>
public readonly record struct Estimate(double Mean, double HalfWidth, int Samples)
{
    public static Estimate Of(IEnumerable<double> values)
    {
        var samples = values.Where(double.IsFinite).ToArray();
        if (samples.Length == 0) return new(double.NaN, double.NaN, 0);
        var mean = samples.Average();
        if (samples.Length == 1) return new(mean, double.NaN, 1);
        var variance = samples.Sum(value => (value - mean) * (value - mean)) / (samples.Length - 1);
        return new(mean, StudentT.Quantile975(samples.Length - 1) * Math.Sqrt(variance / samples.Length), samples.Length);
    }
}

public static class StudentT
{
    private static readonly double[] Table =
    [
        12.7062, 4.3027, 3.1824, 2.7764, 2.5706, 2.4469, 2.3646, 2.3060, 2.2622, 2.2281,
        2.2010, 2.1788, 2.1604, 2.1448, 2.1314, 2.1199, 2.1098, 2.1009, 2.0930, 2.0860,
        2.0796, 2.0739, 2.0687, 2.0639, 2.0595, 2.0555, 2.0518, 2.0484, 2.0452, 2.0423
    ];

    /// <summary>0,975 quantile: exact table up to 30 degrees of freedom, Cornish-Fisher expansion beyond.</summary>
    public static double Quantile975(int degreesOfFreedom)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(degreesOfFreedom);
        if (degreesOfFreedom <= Table.Length) return Table[degreesOfFreedom - 1];
        const double z = 1.959963984540054;
        double n = degreesOfFreedom, z3 = z * z * z, z5 = z3 * z * z, z7 = z5 * z * z;
        return z + (z3 + z) / (4 * n) + (5 * z5 + 16 * z3 + 3 * z) / (96 * n * n)
            + (3 * z7 + 19 * z5 + 17 * z3 - 15 * z) / (384 * n * n * n);
    }
}

/// <summary>What one replication measured between <see cref="Start"/> (end of warm-up) and <see cref="End"/>.</summary>
public sealed record WindowStatistics(double Start, double End, long Completed, double MeanWorkInProcess,
    double MeanWaitingTime, double MeanTimeInSystem, IReadOnlyList<NodeWindow> Nodes, IReadOnlyList<TypeWindow> Types)
{
    public double Length => End - Start;
    public double ThroughputPerHour => Length > 0 ? Completed / Length * 3600 : double.NaN;

    /// <summary>Differences of the cumulative statistics of two snapshots of the same run.</summary>
    internal static WindowStatistics Between(NetworkSnapshot start, NetworkSnapshot end)
    {
        var length = end.Time - start.Time;
        var startNodes = start.Nodes.ToDictionary(node => node.Id, StringComparer.Ordinal);
        var nodes = end.Nodes.Select(node =>
        {
            var before = startNodes[node.Id];
            var transferred = node.Kind == FlowNodeKind.Sink ? node.ReceivedCount - before.ReceivedCount : node.DepartedCount - before.DepartedCount;
            var machine = node.Kind == FlowNodeKind.Processor;
            // Operator and transporter groups and resources report busy time per operator, vehicle or unit, so their utilization is computed the same way.
            return new NodeWindow(node.Id, node.Kind, transferred,
                TimeMean(node.MeanContent, end.Time, before.MeanContent, start.Time),
                NodeKinds.MeasuresUtilization(node.Kind) ? Fraction(node.BusyTime - before.BusyTime, length) : double.NaN,
                machine ? Fraction(node.DownTime - before.DownTime, length) : double.NaN,
                machine ? Fraction(node.SetupTime - before.SetupTime, length) : double.NaN)
            {
                BlockedFraction = machine ? Fraction(node.BlockedTime - before.BlockedTime, length) : double.NaN,
                // Machines off shift and sources outside their arrival schedule.
                OffShiftFraction = machine || node.Kind == FlowNodeKind.Source ? Fraction(node.OffShiftTime - before.OffShiftTime, length) : double.NaN
            };
        }).ToArray();
        var startTypes = start.Types.ToDictionary(type => type.Type);
        var types = end.Types.Select(type =>
        {
            var before = startTypes.GetValueOrDefault(type.Type);
            return new TypeWindow(type.Type, type.CreatedCount - before.CreatedCount, type.CompletedCount - before.CompletedCount,
                type.ConsumedCount - before.ConsumedCount, type.WorkInProcess,
                EntityMean(type.MeanTimeInSystem, type.CompletedCount, before.MeanTimeInSystem, before.CompletedCount),
                EntityMean(type.MeanWaitingTime, type.CompletedCount, before.MeanWaitingTime, before.CompletedCount));
        }).ToArray();
        return new WindowStatistics(start.Time, end.Time, end.CompletedCount - start.CompletedCount,
            TimeMean(end.Statistics.MeanWorkInProcess, end.Time, start.Statistics.MeanWorkInProcess, start.Time),
            EntityMean(end.Statistics.MeanCompletedWaitingTime, end.CompletedCount, start.Statistics.MeanCompletedWaitingTime, start.CompletedCount),
            EntityMean(end.Statistics.MeanCompletedTimeInSystem, end.CompletedCount, start.Statistics.MeanCompletedTimeInSystem, start.CompletedCount),
            Array.AsReadOnly(nodes), Array.AsReadOnly(types));
    }

    private static double Fraction(double time, double length) => length > 0 ? time / length : double.NaN;

    // Time-weighted means from t = 0: the window mean is the difference of the integrals.
    private static double TimeMean(double endMean, double endTime, double startMean, double startTime) =>
        endTime > startTime ? (endMean * endTime - (startTime > 0 ? startMean * startTime : 0)) / (endTime - startTime) : double.NaN;

    // Means over completed entities: the window mean covers the entities that completed in it.
    private static double EntityMean(double endMean, long endCount, double startMean, long startCount)
    {
        var count = endCount - startCount;
        if (count <= 0) return double.NaN;
        return (endMean * endCount - (startCount > 0 ? startMean * startCount : 0)) / count;
    }
}

/// <summary>Transferred counts departures (arrivals for a sink); machine fractions are NaN for other elements.</summary>
public sealed record NodeWindow(string Id, FlowNodeKind Kind, long Transferred, double MeanContent, double Utilization,
    double DownFraction, double SetupFraction)
{
    /// <summary>Machines: fraction of the window outside their work periods (0 without shifts).</summary>
    public double OffShiftFraction { get; init; } = double.NaN;
    public double BlockedFraction { get; init; } = double.NaN;
}

/// <summary>In system is the count at the end of the window; the means cover entities completed in it.</summary>
public sealed record TypeWindow(int Type, long Created, long Completed, long Consumed, long InSystem,
    double MeanTimeInSystem, double MeanWaitingTime);

public sealed record ReplicationResult(int Number, int Seed, WindowStatistics Window, bool Stalled);

public sealed record NodeSummary(string Id, FlowNodeKind Kind, Estimate Transferred, Estimate MeanContent, Estimate Utilization,
    Estimate DownFraction, Estimate SetupFraction)
{
    public Estimate OffShiftFraction { get; init; }
    public Estimate BlockedFraction { get; init; }
}

public sealed record TypeSummary(int Type, Estimate Created, Estimate Completed, Estimate Consumed, Estimate InSystem,
    Estimate MeanTimeInSystem, Estimate MeanWaitingTime);

public sealed record ExperimentSummary(Estimate Completed, Estimate ThroughputPerHour, Estimate MeanWorkInProcess,
    Estimate MeanWaitingTime, Estimate MeanTimeInSystem, IReadOnlyList<NodeSummary> Nodes, IReadOnlyList<TypeSummary> Types);

/// <summary>Finished replications in order; <see cref="IsReplicated"/> says whether the results differ from a plain run.</summary>
public sealed record ExperimentResult(double WarmUp, double Horizon, int RequestedReplications, IReadOnlyList<ReplicationResult> Replications)
{
    public bool IsReplicated => RequestedReplications > 1 || WarmUp > 0;
    public ExperimentSummary Summary { get; } = Summarize(Replications);
    /// <summary>The finished replications measured in intervals (their mean); null when none finished.</summary>
    public RunSeries? Series { get; init; }

    private static ExperimentSummary Summarize(IReadOnlyList<ReplicationResult> replications)
    {
        var windows = replications.Select(replication => replication.Window).ToArray();
        Estimate Over(Func<WindowStatistics, double> measure) => Estimate.Of(windows.Select(measure));
        var nodes = windows.Length == 0 ? [] : windows[0].Nodes.Select((node, index) =>
        {
            Estimate Node(Func<NodeWindow, double> measure) => Estimate.Of(windows.Select(window => measure(window.Nodes[index])));
            return new NodeSummary(node.Id, node.Kind, Node(n => n.Transferred), Node(n => n.MeanContent), Node(n => n.Utilization),
                Node(n => n.DownFraction), Node(n => n.SetupFraction))
            {
                OffShiftFraction = Node(n => n.OffShiftFraction), BlockedFraction = Node(n => n.BlockedFraction)
            };
        }).ToArray();
        // A type missing from a replication had no entities there: counts are zero and means do not exist.
        var types = windows.SelectMany(window => window.Types.Select(type => type.Type)).Distinct().Order().Select(type =>
        {
            var rows = windows.Select(window => window.Types.FirstOrDefault(row => row.Type == type)
                ?? new TypeWindow(type, 0, 0, 0, 0, double.NaN, double.NaN)).ToArray();
            Estimate Type(Func<TypeWindow, double> measure) => Estimate.Of(rows.Select(measure));
            return new TypeSummary(type, Type(t => t.Created), Type(t => t.Completed), Type(t => t.Consumed), Type(t => t.InSystem),
                Type(t => t.MeanTimeInSystem), Type(t => t.MeanWaitingTime));
        }).ToArray();
        return new ExperimentSummary(Over(w => w.Completed), Over(w => w.ThroughputPerHour), Over(w => w.MeanWorkInProcess),
            Over(w => w.MeanWaitingTime), Over(w => w.MeanTimeInSystem), Array.AsReadOnly(nodes), Array.AsReadOnly(types));
    }
}
