using Simulador.Application.Execution;
using Simulador.Model;

namespace Simulador.Application.Analysis;

/// <summary>The result of a finished experiment kept under a name, to compare variants of the model.</summary>
public sealed record Scenario(string Name, ExperimentResult Experiment)
{
    public string? ModelVariantName { get; init; }
}

public enum ScenarioMeasureKind { OutputsPerHour, WorkInProcess, WaitingTime, TimeInSystem, Utilization, Content, Measure, Milestone }

/// <summary>
/// A measure of the plant (<see cref="NodeId"/> null), of one element, or a project measure or milestone
/// (whose name is then in <see cref="NodeId"/>), per replication.
/// </summary>
public sealed record ScenarioMeasure(ScenarioMeasureKind Kind, string? NodeId = null)
{
    /// <summary>Project measures only: the direction of improvement the user chose.</summary>
    public MeasureGoal Goal { get; init; }

    public static IReadOnlyList<ScenarioMeasure> Plant { get; } =
    [
        new(ScenarioMeasureKind.OutputsPerHour), new(ScenarioMeasureKind.WorkInProcess),
        new(ScenarioMeasureKind.WaitingTime), new(ScenarioMeasureKind.TimeInSystem)
    ];

    public string Label => Kind switch
    {
        ScenarioMeasureKind.OutputsPerHour => "Salidas por hora",
        ScenarioMeasureKind.WorkInProcess => "En el sistema",
        ScenarioMeasureKind.WaitingTime => "Espera media",
        ScenarioMeasureKind.TimeInSystem => "Permanencia media",
        ScenarioMeasureKind.Utilization => $"Utilización · {NodeId}",
        ScenarioMeasureKind.Measure => NodeId!,
        ScenarioMeasureKind.Milestone => $"Hito · {NodeId}",
        _ => $"Contenido medio · {NodeId}"
    };

    /// <summary>Utilizations are fractions, shown as percentages.</summary>
    public bool IsPercent => Kind == ScenarioMeasureKind.Utilization;
    public string Unit => Kind is ScenarioMeasureKind.WaitingTime or ScenarioMeasureKind.TimeInSystem or ScenarioMeasureKind.Milestone ? " s" : "";

    public bool? HigherIsBetter => Kind switch
    {
        ScenarioMeasureKind.OutputsPerHour => true,
        ScenarioMeasureKind.WorkInProcess or ScenarioMeasureKind.WaitingTime or ScenarioMeasureKind.TimeInSystem
            or ScenarioMeasureKind.Milestone => false,
        ScenarioMeasureKind.Measure => Goal switch { MeasureGoal.Maximize => true, MeasureGoal.Minimize => false, _ => null },
        _ => null
    };

    /// <summary>The value in one replication: NaN when it does not exist there (an element the scenario lacks).</summary>
    internal double ValueOf(WindowStatistics window)
    {
        switch (Kind)
        {
            case ScenarioMeasureKind.OutputsPerHour: return window.ThroughputPerHour;
            case ScenarioMeasureKind.WorkInProcess: return window.MeanWorkInProcess;
            case ScenarioMeasureKind.WaitingTime: return window.MeanWaitingTime;
            case ScenarioMeasureKind.TimeInSystem: return window.MeanTimeInSystem;
            case ScenarioMeasureKind.Measure:
                return window.Measures.FirstOrDefault(measure => string.Equals(measure.Name, NodeId, StringComparison.OrdinalIgnoreCase))?.Value ?? double.NaN;
            case ScenarioMeasureKind.Milestone:
                return window.Milestones.FirstOrDefault(milestone => string.Equals(milestone.Name, NodeId, StringComparison.OrdinalIgnoreCase))?.MeanDuration ?? double.NaN;
        }
        var node = window.Nodes.FirstOrDefault(candidate => string.Equals(candidate.Id, NodeId, StringComparison.Ordinal));
        if (node is null) return double.NaN;
        return Kind == ScenarioMeasureKind.Utilization ? node.Utilization : node.MeanContent;
    }
}

/// <summary>Scenario minus base, with its 95 % half-width; NaN half-width when there is no interval (one replication).</summary>
public readonly record struct Difference(double Mean, double HalfWidth, bool Paired)
{
    public bool HasSeedOverlap { get; init; }

    /// <summary>The interval leaves out 0: the difference is not noise.</summary>
    public bool IsClear => double.IsFinite(Mean) && double.IsFinite(HalfWidth) && Math.Abs(Mean) > HalfWidth;
}

/// <summary>
/// Compares scenarios measure by measure. With the same seeds and replications the difference is paired
/// (replication k against replication k: common random numbers cancel much of the noise); Welch requires disjoint seeds.
/// </summary>
public static class ScenarioComparison
{
    /// <summary>The plant measures, the project measures and milestones, and those of every element of any scenario, in order of appearance.</summary>
    public static IReadOnlyList<ScenarioMeasure> Measures(IEnumerable<Scenario> scenarios)
    {
        var list = scenarios as IReadOnlyCollection<Scenario> ?? scenarios.ToArray();
        return [.. ScenarioMeasure.Plant, .. ProjectMeasures(list), .. ElementMeasures(list)];
    }

    /// <summary>
    /// The user's measures (with the goal of the first scenario that has them) and then the milestones, by name
    /// ignoring case, in order of appearance.
    /// </summary>
    public static IReadOnlyList<ScenarioMeasure> ProjectMeasures(IEnumerable<Scenario> scenarios)
    {
        var summaries = scenarios.Select(scenario => scenario.Experiment.Summary).ToArray();
        var measures = new List<ScenarioMeasure>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var measure in summaries.SelectMany(summary => summary.Measures))
            if (seen.Add(measure.Name)) measures.Add(new(ScenarioMeasureKind.Measure, measure.Name) { Goal = measure.Goal });
        seen.Clear();
        foreach (var milestone in summaries.SelectMany(summary => summary.Milestones))
            if (seen.Add(milestone.Name)) measures.Add(new(ScenarioMeasureKind.Milestone, milestone.Name));
        return measures;
    }

    /// <summary>Utilization of machines, groups and resources; mean content of what holds parts.</summary>
    public static IReadOnlyList<ScenarioMeasure> ElementMeasures(IEnumerable<Scenario> scenarios)
    {
        var measures = new List<ScenarioMeasure>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in scenarios.SelectMany(scenario => scenario.Experiment.Summary.Nodes))
        {
            if (!seen.Add(node.Id)) continue;
            if (NodeKinds.MeasuresUtilization(node.Kind)) measures.Add(new(ScenarioMeasureKind.Utilization, node.Id));
            if (NodeKinds.HoldsParts(node.Kind)) measures.Add(new(ScenarioMeasureKind.Content, node.Id));
        }
        return measures;
    }

    public static Estimate EstimateOf(ExperimentResult experiment, ScenarioMeasure measure) =>
        Estimate.Of(experiment.Replications.Select(replication => measure.ValueOf(replication.Window)));

    public static Scenario? Best(IReadOnlyList<Scenario> scenarios, ScenarioMeasure measure)
    {
        if (measure.HigherIsBetter is not { } higher) return null;
        Scenario? best = null;
        var bestScore = double.NegativeInfinity;
        foreach (var scenario in scenarios)
        {
            var mean = EstimateOf(scenario.Experiment, measure).Mean;
            var score = higher ? mean : -mean;
            if (!double.IsFinite(score) || score <= bestScore) continue;
            best = scenario;
            bestScore = score;
        }
        return best;
    }

    /// <summary>Same number of replications with the same seeds, in order.</summary>
    public static bool ArePaired(ExperimentResult scenario, ExperimentResult baseline) =>
        scenario.Replications.Count == baseline.Replications.Count
        && scenario.Replications.Select(replication => replication.Seed).SequenceEqual(baseline.Replications.Select(replication => replication.Seed));

    public static bool HasUnpairedOverlap(ExperimentResult scenario, ExperimentResult baseline) =>
        !ArePaired(scenario, baseline) && SharesSeeds(scenario, baseline);

    private static bool SharesSeeds(ExperimentResult scenario, ExperimentResult baseline) =>
        scenario.Replications.Select(r => r.Seed).Intersect(baseline.Replications.Select(r => r.Seed)).Any();

    /// <summary>Scenario minus base; null when the measure does not exist in one of them.</summary>
    public static Difference? Compare(ExperimentResult scenario, ExperimentResult baseline, ScenarioMeasure measure)
    {
        if (ArePaired(scenario, baseline))
        {
            var differences = scenario.Replications.Zip(baseline.Replications,
                (x, y) => measure.ValueOf(x.Window) - measure.ValueOf(y.Window)).ToArray();
            var paired = Estimate.Of(differences);
            return paired.Samples == 0 ? null : new Difference(paired.Mean, paired.HalfWidth, Paired: true);
        }
        var a = Sample(scenario, measure);
        var b = Sample(baseline, measure);
        if (a.Length == 0 || b.Length == 0) return null;
        var mean = a.Average() - b.Average();
        if (SharesSeeds(scenario, baseline))
            return new Difference(mean, double.NaN, Paired: false) { HasSeedOverlap = true };
        if (a.Length < 2 || b.Length < 2) return new Difference(mean, double.NaN, Paired: false);
        var (va, vb) = (Variance(a) / a.Length, Variance(b) / b.Length);
        var error = va + vb;
        if (error == 0) return new Difference(mean, 0, Paired: false);
        // Welch–Satterthwaite degrees of freedom, rounded down (conservative).
        var freedom = error * error / (va * va / (a.Length - 1) + vb * vb / (b.Length - 1));
        var degrees = Math.Max(1, (int)Math.Min(Math.Floor(freedom), int.MaxValue));
        return new Difference(mean, StudentT.Quantile975(degrees) * Math.Sqrt(error), Paired: false);
    }

    private static double[] Sample(ExperimentResult experiment, ScenarioMeasure measure) =>
        experiment.Replications.Select(replication => measure.ValueOf(replication.Window)).Where(double.IsFinite).ToArray();

    private static double Variance(double[] values)
    {
        var mean = values.Average();
        return values.Sum(value => (value - mean) * (value - mean)) / (values.Length - 1);
    }
}
