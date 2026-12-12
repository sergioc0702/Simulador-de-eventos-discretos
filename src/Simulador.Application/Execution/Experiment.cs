using Simulador.Application.Analysis;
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

    /// <summary>
    /// The <paramref name="probability"/> quantile for any level (Bonferroni intervals need levels other than
    /// 0,975): the distribution function is inverted by bisection to full double precision.
    /// </summary>
    public static double Quantile(double probability, int degreesOfFreedom)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(degreesOfFreedom);
        if (!(probability > 0 && probability < 1)) throw new ArgumentOutOfRangeException(nameof(probability), probability, "Use a probability between 0 and 1.");
        if (probability == 0.5) return 0;
        if (probability < 0.5) return -Quantile(1 - probability, degreesOfFreedom);
        double low = 0, high = 1;
        while (Cdf(high, degreesOfFreedom) < probability && high < 1e300) high *= 2;
        for (var i = 0; i < 400 && high - low > 1e-15 * high; i++)
        {
            var middle = (low + high) / 2;
            if (Cdf(middle, degreesOfFreedom) < probability) low = middle;
            else high = middle;
        }
        return (low + high) / 2;
    }

    /// <summary>P(T ≤ t) with <paramref name="degreesOfFreedom"/> degrees of freedom.</summary>
    public static double Cdf(double t, int degreesOfFreedom)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(degreesOfFreedom);
        if (double.IsNaN(t)) return double.NaN;
        double v = degreesOfFreedom;
        var tail = 0.5 * RegularizedBeta(v / (v + t * t), v / 2, 0.5);
        return t >= 0 ? 1 - tail : tail;
    }

    private static readonly double[] Lanczos =
    [
        0.99999999999980993, 676.5203681218851, -1259.1392167224028, 771.32342877765313, -176.61502916214059,
        12.507343278686905, -0.13857109526572012, 9.9843695780195716e-6, 1.5056327351493116e-7
    ];

    private static double LogGamma(double x)
    {
        if (x < 0.5) return Math.Log(Math.PI / Math.Sin(Math.PI * x)) - LogGamma(1 - x);
        x -= 1;
        var sum = Lanczos[0];
        for (var i = 1; i < Lanczos.Length; i++) sum += Lanczos[i] / (x + i);
        var t = x + 7.5;
        return 0.5 * Math.Log(2 * Math.PI) + (x + 0.5) * Math.Log(t) - t + Math.Log(sum);
    }

    private static double RegularizedBeta(double x, double a, double b)
    {
        if (x <= 0) return 0;
        if (x >= 1) return 1;
        var front = Math.Exp(LogGamma(a + b) - LogGamma(a) - LogGamma(b) + a * Math.Log(x) + b * Math.Log(1 - x));
        return x < (a + 1) / (a + b + 2) ? front * BetaFraction(x, a, b) / a : 1 - front * BetaFraction(1 - x, b, a) / b;
    }

    // Continued fraction of the incomplete beta function (modified Lentz method).
    private static double BetaFraction(double x, double a, double b)
    {
        const double tiny = 1e-300;
        double sum = a + b, next = a + 1, previous = a - 1, c = 1, d = 1 - sum * x / next;
        d = 1 / (Math.Abs(d) < tiny ? tiny : d);
        var h = d;
        for (var m = 1; m <= 500; m++)
        {
            var m2 = 2 * m;
            var term = m * (b - m) * x / ((previous + m2) * (a + m2));
            d = 1 + term * d; d = 1 / (Math.Abs(d) < tiny ? tiny : d);
            c = 1 + term / c; if (Math.Abs(c) < tiny) c = tiny;
            h *= d * c;
            term = -(a + m) * (sum + m) * x / ((a + m2) * (next + m2));
            d = 1 + term * d; d = 1 / (Math.Abs(d) < tiny ? tiny : d);
            c = 1 + term / c; if (Math.Abs(c) < tiny) c = tiny;
            var step = d * c;
            h *= step;
            if (Math.Abs(step - 1) < 1e-16) break;
        }
        return h;
    }
}

/// <summary>What one replication measured between <see cref="Start"/> (end of warm-up) and <see cref="End"/>.</summary>
public sealed record WindowStatistics(double Start, double End, long Completed, double MeanWorkInProcess,
    double MeanWaitingTime, double MeanTimeInSystem, IReadOnlyList<NodeWindow> Nodes, IReadOnlyList<TypeWindow> Types)
{
    public double Length => End - Start;
    public double ThroughputPerHour => Length > 0 ? Completed / Length * 3600 : double.NaN;
    /// <summary>The milestones of the network, in order: those reached in the window and their mean duration.</summary>
    public IReadOnlyList<MilestoneWindow> Milestones { get; init; } = [];
    /// <summary>The project measures computed on this window, in the project's order.</summary>
    public IReadOnlyList<MeasureWindow> Measures { get; init; } = [];

    /// <summary>Differences of the cumulative statistics of two snapshots of the same run.</summary>
    internal static WindowStatistics Between(NetworkSnapshot start, NetworkSnapshot end)
    {
        var startNodes = start.Nodes.ToDictionary(node => node.Id, StringComparer.Ordinal);
        var nodes = end.Nodes.Select(node => NodeBetween(startNodes[node.Id], node, start.Time, end.Time)).ToArray();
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
            Array.AsReadOnly(nodes), Array.AsReadOnly(types))
        {
            Milestones = Array.AsReadOnly(end.Milestones.Select((milestone, index) =>
            {
                var before = start.Milestones[index];
                var count = milestone.Count - before.Count;
                return new MilestoneWindow(milestone.Name, count, count > 0 ? (milestone.TotalDuration - before.TotalDuration) / count : double.NaN);
            }).ToArray())
        };
    }

    internal static NodeWindow NodeBetween(NodeSnapshot before, NodeSnapshot node, double startTime, double endTime)
    {
        var length = endTime - startTime;
        var transferred = node.Kind == FlowNodeKind.Sink ? node.ReceivedCount - before.ReceivedCount : node.DepartedCount - before.DepartedCount;
        var machine = node.Kind == FlowNodeKind.Processor;
        // Operator and transporter groups and resources report busy time per operator, vehicle or unit, so their utilization is computed the same way.
        return new NodeWindow(node.Id, node.Kind, transferred,
            TimeMean(node.MeanContent, endTime, before.MeanContent, startTime),
            NodeKinds.MeasuresUtilization(node.Kind) ? Fraction(node.BusyTime - before.BusyTime, length) : double.NaN,
            machine ? Fraction(node.DownTime - before.DownTime, length) : double.NaN,
            machine ? Fraction(node.SetupTime - before.SetupTime, length) : double.NaN)
        {
            BlockedFraction = machine ? Fraction(node.BlockedTime - before.BlockedTime, length) : double.NaN,
            // Machines off shift and sources outside their arrival schedule.
            OffShiftFraction = machine || node.Kind == FlowNodeKind.Source ? Fraction(node.OffShiftTime - before.OffShiftTime, length) : double.NaN
        };
    }

    private static double Fraction(double time, double length) => length > 0 ? time / length : double.NaN;

    // Time-weighted means from t = 0: the window mean is the difference of the integrals.
    private static double TimeMean(double endMean, double endTime, double startMean, double startTime) =>
        endTime > startTime ? (endMean * endTime - (startTime > 0 ? startMean * startTime : 0)) / (endTime - startTime) : double.NaN;

    // Means over completed entities: the window mean covers the entities that completed in it.
    internal static double EntityMean(double endMean, long endCount, double startMean, long startCount)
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

/// <summary>Milestones reached in the window; the mean duration is NaN when none was.</summary>
public sealed record MilestoneWindow(string Name, long Count, double MeanDuration);

/// <summary>A project measure in one window; NaN when it could not be computed there.</summary>
public sealed record MeasureWindow(string Name, MeasureGoal Goal, double Value);

public sealed record ReplicationResult(int Number, int Seed, WindowStatistics Window, bool Stalled)
{
    public CostSheet? Costs { get; init; }
}

public sealed record NodeSummary(string Id, FlowNodeKind Kind, Estimate Transferred, Estimate MeanContent, Estimate Utilization,
    Estimate DownFraction, Estimate SetupFraction)
{
    public Estimate OffShiftFraction { get; init; }
    public Estimate BlockedFraction { get; init; }
}

public sealed record TypeSummary(int Type, Estimate Created, Estimate Completed, Estimate Consumed, Estimate InSystem,
    Estimate MeanTimeInSystem, Estimate MeanWaitingTime);

public sealed record MilestoneSummary(string Name, Estimate Count, Estimate MeanDuration);

public sealed record MeasureSummary(string Name, MeasureGoal Goal, Estimate Value);

public sealed record ExperimentSummary(Estimate Completed, Estimate ThroughputPerHour, Estimate MeanWorkInProcess,
    Estimate MeanWaitingTime, Estimate MeanTimeInSystem, IReadOnlyList<NodeSummary> Nodes, IReadOnlyList<TypeSummary> Types)
{
    public IReadOnlyList<MilestoneSummary> Milestones { get; init; } = [];
    public IReadOnlyList<MeasureSummary> Measures { get; init; } = [];
    public Estimate CostTotal { get; init; }
    public Estimate CostPerPart { get; init; }
}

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
        var milestones = windows.Length == 0 ? [] : windows[0].Milestones.Select((milestone, index) => new MilestoneSummary(milestone.Name,
            Over(window => window.Milestones[index].Count), Over(window => window.Milestones[index].MeanDuration))).ToArray();
        var measures = windows.Length == 0 ? [] : windows[0].Measures.Select((measure, index) =>
            new MeasureSummary(measure.Name, measure.Goal, Over(window => window.Measures[index].Value))).ToArray();
        return new ExperimentSummary(Over(w => w.Completed), Over(w => w.ThroughputPerHour), Over(w => w.MeanWorkInProcess),
            Over(w => w.MeanWaitingTime), Over(w => w.MeanTimeInSystem), Array.AsReadOnly(nodes), Array.AsReadOnly(types))
        {
            Milestones = Array.AsReadOnly(milestones), Measures = Array.AsReadOnly(measures),
            CostTotal = Estimate.Of(replications.Select(run => run.Costs?.Total ?? double.NaN)),
            CostPerPart = Estimate.Of(replications.Select(run => run.Costs?.PerCompletedPart ?? double.NaN))
        };
    }
}
