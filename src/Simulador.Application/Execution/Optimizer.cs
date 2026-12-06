using System.Globalization;
using Simulador.Application.Analysis;
using Simulador.Application.Editing;

namespace Simulador.Application.Execution;

/// <summary>
/// What to optimize: <see cref="Objective"/> (a measure with a direction) over a grid of 1 to
/// <see cref="SweepRange.MaxParameters"/> parameters, trying at most <see cref="Budget"/> combinations.
/// </summary>
public sealed record OptimizationRequest(ScenarioMeasure Objective, IReadOnlyList<SweepRange> Variables, int Budget = OptimizationRequest.DefaultBudget)
{
    public const int DefaultBudget = 30;
    public const int MaxBudget = 100;
    /// <summary>Values one parameter may take in the grid.</summary>
    public const int MaxAxisValues = 1000;
}

public sealed record OptimizationProgress(int Tried, int Limit, string Name);

public enum OptimizationStatus { Completed, Cancelled, Faulted }

/// <summary>How a combination compares with the best one, with Bonferroni-corrected paired intervals.</summary>
public enum TrialVerdict
{
    Best,
    /// <summary>Its interval against the best includes «no worse»: it may be as good.</summary>
    NotDistinguishable,
    /// <summary>Clearly worse than the best, even after the correction.</summary>
    Worse,
    /// <summary>Not enough replications with a value for an interval.</summary>
    Undetermined,
    /// <summary>The objective could not be computed in any replication.</summary>
    NoValue
}

/// <summary>One combination tried, in the order it was tried (<see cref="Number"/> from 1).</summary>
public sealed record OptimizationTrial(int Number, string Name, IReadOnlyDictionary<string, double> Values,
    ExperimentResult Experiment, Estimate Objective)
{
    public TrialVerdict Verdict { get; init; }
    /// <summary>This combination minus the best, paired, with its Bonferroni half-width; null for the best.</summary>
    public Difference? FromBest { get; init; }
}

public sealed record OptimizationResult(OptimizationStatus Status, ScenarioMeasure Objective, IReadOnlyList<OptimizationTrial> Trials)
{
    public const int MaxSelected = 5;
    public string? Error { get; init; }
    /// <summary>Combinations in the grid and whether all of them were tried (otherwise a pattern search ran).</summary>
    public double GridSize { get; init; }
    public bool Exhaustive { get; init; }
    /// <summary>Combinations not run because the model does not admit them (e.g. fewer operators than a machine needs).</summary>
    public int Skipped { get; init; }
    /// <summary>With one replication there are no intervals: only the best is selected.</summary>
    public bool HasIntervals { get; init; }
    /// <summary>The joint confidence of the comparisons with the best (95 %).</summary>
    public const double JointConfidence = 0.95;

    public OptimizationTrial? Best => Trials.FirstOrDefault(trial => trial.Verdict == TrialVerdict.Best);

    /// <summary>The best and those that do not differ clearly from it, best objective first; at most <see cref="MaxSelected"/>.</summary>
    public IReadOnlyList<OptimizationTrial> Selected
    {
        get
        {
            if (Best is not { } best) return [];
            var higher = Objective.HigherIsBetter == true;
            return [best, .. Trials.Where(trial => trial.Verdict == TrialVerdict.NotDistinguishable)
                .OrderBy(trial => higher ? -trial.Objective.Mean : trial.Objective.Mean).ThenBy(trial => trial.Number)
                .Take(MaxSelected - 1)];
        }
    }
}

/// <summary>
/// Searches the combination of parameters with the best objective. Each combination runs with the project's
/// seeds and replications (common random numbers), so the comparisons are paired. If the grid fits in the
/// budget every combination is tried; otherwise a pattern search starts at the grid point nearest the current
/// values, tries the neighbours (±1 step per parameter, in order) and moves to the best while it improves.
/// Same model, seed and budget give the same combinations and the same result.
/// </summary>
public static class Optimizer
{
    public static Task<OptimizationResult> RunAsync(SimulationProject project, OptimizationRequest request,
        IProgress<OptimizationProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(request);
        var (objective, axes) = Prepare(project, request);
        return Task.Run(() => new Search(project, objective, axes, request.Budget, progress, cancellationToken).RunAsync(), CancellationToken.None);
    }

    /// <summary>Checks the request against the project before running; the message says what to change.</summary>
    public static void Validate(SimulationProject project, OptimizationRequest request)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(request);
        _ = Prepare(project, request);
    }

    /// <summary>Checks the request against the project: the objective with its direction and the parameter grid.</summary>
    private static (ScenarioMeasure Objective, (ModelParameter Parameter, IReadOnlyList<double> Values)[] Axes) Prepare(
        SimulationProject project, OptimizationRequest request)
    {
        project.Validate();
        if (request.Budget is < 1 or > OptimizationRequest.MaxBudget)
            throw new ArgumentException($"El presupuesto debe estar entre 1 y {OptimizationRequest.MaxBudget} combinaciones.");
        var objective = Objective(project, request.Objective);
        if (request.Variables is null || request.Variables.Count is 0 or > SweepRange.MaxParameters)
            throw new ArgumentException($"Elige entre 1 y {SweepRange.MaxParameters} parámetros para optimizar.");
        var axes = new List<(ModelParameter Parameter, IReadOnlyList<double> Values)>();
        foreach (var variable in request.Variables)
        {
            ArgumentNullException.ThrowIfNull(variable);
            var parameter = project.FindParameter(variable.Parameter);
            if (axes.Any(axis => ReferenceEquals(axis.Parameter, parameter)))
                throw new ArgumentException($"«{parameter.Name}» aparece dos veces.");
            var (values, count) = variable.Values(OptimizationRequest.MaxAxisValues);
            if (count > OptimizationRequest.MaxAxisValues)
                throw new ArgumentException($"«{parameter.Name}» tendría más de {OptimizationRequest.MaxAxisValues} valores. Aumenta el paso.");
            axes.Add((parameter, values));
        }
        return (objective, axes.ToArray());
    }

    private static ScenarioMeasure Objective(SimulationProject project, ScenarioMeasure? requested)
    {
        ArgumentNullException.ThrowIfNull(requested);
        switch (requested.Kind)
        {
            case ScenarioMeasureKind.Measure:
                var measure = project.Measures.FirstOrDefault(item => string.Equals(item.Name, requested.NodeId, StringComparison.OrdinalIgnoreCase))
                    ?? throw new ArgumentException($"La medida «{requested.NodeId}» no existe.");
                if (measure.Goal == MeasureGoal.None)
                    throw new ArgumentException($"La medida «{measure.Name}» no tiene objetivo. Elige maximizar o minimizar en Medidas y hitos.");
                return new ScenarioMeasure(ScenarioMeasureKind.Measure, measure.Name) { Goal = measure.Goal };
            case ScenarioMeasureKind.Milestone:
                var milestone = project.Network.Milestones.FirstOrDefault(item => string.Equals(item.Name, requested.NodeId, StringComparison.OrdinalIgnoreCase))
                    ?? throw new ArgumentException($"El hito «{requested.NodeId}» no existe.");
                return new ScenarioMeasure(ScenarioMeasureKind.Milestone, milestone.Name);
        }
        if (requested.HigherIsBetter is null)
            throw new ArgumentException("Elige un objetivo con dirección: un indicador de la planta, un hito o una medida propia con objetivo.");
        return requested;
    }

    private sealed class Search(SimulationProject project, ScenarioMeasure objective,
        (ModelParameter Parameter, IReadOnlyList<double> Values)[] axes, int budget,
        IProgress<OptimizationProgress>? progress, CancellationToken cancellationToken)
    {
        private readonly bool _higher = objective.HigherIsBetter == true;
        private readonly List<OptimizationTrial> _trials = [];
        // Every point visited: its trial, or null when the model does not admit it.
        private readonly Dictionary<string, OptimizationTrial?> _visited = new(StringComparer.Ordinal);
        private int _skipped;
        private OptimizationStatus _status = OptimizationStatus.Completed;
        private string? _error;

        private double GridSize => axes.Aggregate(1d, (product, axis) => product * axis.Values.Count);

        internal async Task<OptimizationResult> RunAsync()
        {
            var exhaustive = GridSize <= budget;
            if (exhaustive)
            {
                foreach (var point in EditorDocument.Combinations(axes.Select(axis => axis.Values).ToArray()))
                    if (!await TryAsync(Indexes(point), (int)GridSize)) break;
            }
            else await PatternSearchAsync();
            return Select(exhaustive);
        }

        private async Task PatternSearchAsync()
        {
            var current = axes.Select(axis => Nearest(axis.Values, axis.Parameter.Read(project.Network))).ToArray();
            if (!await TryAsync(current, budget)) return;
            if (_visited[Key(current)] is null)
            {
                _status = OptimizationStatus.Faulted;
                _error = $"La combinación de partida «{Name(current)}» no es válida en el modelo. Ajusta los rangos.";
                return;
            }
            while (_trials.Count < budget)
            {
                var best = current;
                for (var axis = 0; axis < axes.Length && _trials.Count < budget; axis++)
                    foreach (var direction in (int[])[-1, 1])
                    {
                        var neighbour = (int[])current.Clone();
                        neighbour[axis] += direction;
                        if (neighbour[axis] < 0 || neighbour[axis] >= axes[axis].Values.Count) continue;
                        if (!await TryAsync(neighbour, budget)) return;
                        if (Better(neighbour, best)) best = neighbour;
                        if (_trials.Count >= budget) break;
                    }
                if (ReferenceEquals(best, current)) return;
                current = best;
            }
        }

        /// <summary>Runs the point unless it was visited; false when the search must stop (cancelled, failed or out of budget).</summary>
        private async Task<bool> TryAsync(int[] point, int limit)
        {
            var key = Key(point);
            if (_visited.ContainsKey(key)) return true;
            if (_trials.Count >= budget) return false;
            if (cancellationToken.IsCancellationRequested)
            {
                _status = OptimizationStatus.Cancelled;
                return false;
            }
            var name = Name(point);
            var values = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < axes.Length; i++) values[axes[i].Parameter.Name] = axes[i].Values[point[i]];
            SimulationProject variant;
            try
            {
                var scenario = new ModelScenario(name, values);
                variant = scenario.Materialize(project);
                variant.Validate();
            }
            catch (ArgumentException)
            {
                _visited[key] = null;
                _skipped++;
                return true;
            }
            progress?.Report(new OptimizationProgress(_trials.Count + 1, Math.Min(limit, budget), name));
            ExecutionResult result;
            try
            {
                result = await new ProjectRunner().RunAsync(variant, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                _status = OptimizationStatus.Cancelled;
                return false;
            }
            if (result.Status == ExecutionStatus.Cancelled)
            {
                _status = OptimizationStatus.Cancelled;
                return false;
            }
            if (result.Status == ExecutionStatus.Faulted)
            {
                _status = OptimizationStatus.Faulted;
                _error = $"«{name}»: {result.Error}";
                return false;
            }
            var experiment = result.Experiment!;
            var trial = new OptimizationTrial(_trials.Count + 1, name, values, experiment, ScenarioComparison.EstimateOf(experiment, objective));
            _trials.Add(trial);
            _visited[key] = trial;
            return true;
        }

        /// <summary><paramref name="candidate"/> has a strictly better mean than <paramref name="incumbent"/>.</summary>
        private bool Better(int[] candidate, int[] incumbent)
        {
            var a = _visited.GetValueOrDefault(Key(candidate))?.Objective.Mean ?? double.NaN;
            var b = _visited.GetValueOrDefault(Key(incumbent))?.Objective.Mean ?? double.NaN;
            if (!double.IsFinite(a)) return false;
            if (!double.IsFinite(b)) return true;
            return _higher ? a > b : a < b;
        }

        private OptimizationResult Select(bool exhaustive)
        {
            var replicated = project.Run.Replications > 1;
            var valued = _trials.Where(trial => double.IsFinite(trial.Objective.Mean)).ToArray();
            var best = valued.OrderBy(trial => _higher ? -trial.Objective.Mean : trial.Objective.Mean).ThenBy(trial => trial.Number).FirstOrDefault();
            var comparisons = Math.Max(1, valued.Length - 1);
            var level = 1 - (1 - OptimizationResult.JointConfidence) / (2 * comparisons);
            var trials = _trials.Select(trial =>
            {
                if (best is null || !double.IsFinite(trial.Objective.Mean)) return trial with { Verdict = TrialVerdict.NoValue };
                if (ReferenceEquals(trial, best)) return trial with { Verdict = TrialVerdict.Best };
                var difference = PairedDifference(trial, best, level);
                var verdict = !replicated || !double.IsFinite(difference.HalfWidth) ? TrialVerdict.Undetermined
                    : (_higher ? difference.Mean + difference.HalfWidth < 0 : difference.Mean - difference.HalfWidth > 0) ? TrialVerdict.Worse
                    : TrialVerdict.NotDistinguishable;
                return trial with { Verdict = verdict, FromBest = difference };
            }).ToArray();
            return new OptimizationResult(_status, objective, Array.AsReadOnly(trials))
            {
                Error = _error, GridSize = GridSize, Exhaustive = exhaustive && _status == OptimizationStatus.Completed,
                Skipped = _skipped, HasIntervals = replicated
            };
        }

        /// <summary>Replication k against replication k (same seeds); the half-width at <paramref name="level"/>.</summary>
        private Difference PairedDifference(OptimizationTrial trial, OptimizationTrial best, double level)
        {
            var differences = trial.Experiment.Replications.Zip(best.Experiment.Replications,
                (x, y) => objective.ValueOf(x.Window) - objective.ValueOf(y.Window)).Where(double.IsFinite).ToArray();
            if (differences.Length == 0) return new Difference(double.NaN, double.NaN, Paired: true);
            var mean = differences.Average();
            if (differences.Length < 2) return new Difference(mean, double.NaN, Paired: true);
            var variance = differences.Sum(value => (value - mean) * (value - mean)) / (differences.Length - 1);
            return new Difference(mean, StudentT.Quantile(level, differences.Length - 1) * Math.Sqrt(variance / differences.Length), Paired: true);
        }

        private int[] Indexes(double[] point) => point.Select((value, axis) => IndexOf(axes[axis].Values, value)).ToArray();

        private static int IndexOf(IReadOnlyList<double> values, double value)
        {
            for (var i = 0; i < values.Count; i++) if (values[i] == value) return i;
            throw new InvalidOperationException("The value is not in the grid.");
        }

        /// <summary>The grid value nearest <paramref name="value"/>; the lower one on a tie.</summary>
        private static int Nearest(IReadOnlyList<double> values, double value)
        {
            var best = 0;
            for (var i = 1; i < values.Count; i++)
                if (Math.Abs(values[i] - value) < Math.Abs(values[best] - value)) best = i;
            return best;
        }

        private static string Key(int[] point) => string.Join(",", point);

        private string Name(int[] point) => string.Join("; ", axes.Select((axis, i) =>
            $"{axis.Parameter.Name} = {axis.Values[point[i]].ToString("G", CultureInfo.InvariantCulture)}"));
    }
}
