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

    /// <summary>Adaptive mode takes From and To from each range and ignores Step.</summary>
    public OptimizationMode Mode { get; init; }
    public IReadOnlyList<OptimizationConstraint> Constraints { get; init; } = [];
}

public enum OptimizationMode { Grid, Adaptive }
public enum ConstraintRelation { AtLeast, AtMost }

public sealed record OptimizationConstraint(ScenarioMeasure Measure, ConstraintRelation Relation, double Limit);
public sealed record ConstraintViolation(OptimizationConstraint Constraint, double Mean);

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
    NoValue,
    Infeasible
}

/// <summary>One combination tried, in the order it was tried (<see cref="Number"/> from 1).</summary>
public sealed record OptimizationTrial(int Number, string Name, IReadOnlyDictionary<string, double> Values,
    ExperimentResult Experiment, Estimate Objective)
{
    public TrialVerdict Verdict { get; init; }
    public IReadOnlyList<ConstraintViolation> Violations { get; init; } = [];
    /// <summary>This combination minus the best, paired, with its Bonferroni half-width; null for the best.</summary>
    public Difference? FromBest { get; init; }
}

public sealed record OptimizationResult(OptimizationStatus Status, ScenarioMeasure Objective, IReadOnlyList<OptimizationTrial> Trials)
{
    public const int MaxSelected = 5;
    public string? Error { get; init; }
    /// <summary>Combinations in the grid and whether all of them were tried (otherwise a pattern search ran).</summary>
    public double GridSize { get; init; }
    public OptimizationMode Mode { get; init; }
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
        var prepared = Prepare(project, request);
        return Task.Run(() => new Search(project, prepared, request.Budget, progress, cancellationToken).RunAsync(),
            CancellationToken.None);
    }

    /// <summary>Checks the request against the project before running; the message says what to change.</summary>
    public static void Validate(SimulationProject project, OptimizationRequest request)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(request);
        _ = Prepare(project, request);
    }

    private sealed record Axis(ModelParameter Parameter, IReadOnlyList<double> Values, AdaptiveOptimizationAxis? Bounds = null);
    private sealed record Prepared(ScenarioMeasure Objective, Axis[] Axes, OptimizationConstraint[] Constraints, OptimizationMode Mode);

    private static Prepared Prepare(SimulationProject project, OptimizationRequest request)
    {
        project.Validate();
        if (request.Budget is < 1 or > OptimizationRequest.MaxBudget)
            throw new ArgumentException($"El presupuesto debe estar entre 1 y {OptimizationRequest.MaxBudget} combinaciones.");
        var objective = Objective(project, request.Objective);
        if (request.Variables is null || request.Variables.Count is 0 or > SweepRange.MaxParameters)
            throw new ArgumentException($"Elige entre 1 y {SweepRange.MaxParameters} parámetros para optimizar.");
        if (!Enum.IsDefined(request.Mode)) throw new ArgumentException("Elige un método de búsqueda válido.");
        ArgumentNullException.ThrowIfNull(request.Constraints);
        var constraints = request.Constraints.Select(constraint => ValidateConstraint(project, constraint)).ToArray();
        var axes = new List<Axis>();
        foreach (var variable in request.Variables)
        {
            ArgumentNullException.ThrowIfNull(variable);
            var parameter = project.FindParameter(variable.Parameter);
            if (axes.Any(axis => ReferenceEquals(axis.Parameter, parameter)))
                throw new ArgumentException($"«{parameter.Name}» aparece dos veces.");
            if (request.Mode == OptimizationMode.Adaptive)
            {
                axes.Add(new Axis(parameter, [], AdaptiveOptimizationAxis.Create(parameter, variable)));
                continue;
            }
            var (values, count) = variable.Values(OptimizationRequest.MaxAxisValues);
            if (count > OptimizationRequest.MaxAxisValues)
                throw new ArgumentException($"«{parameter.Name}» tendría más de {OptimizationRequest.MaxAxisValues} valores. Aumenta el paso.");
            axes.Add(new Axis(parameter, values));
        }
        return new(objective, axes.ToArray(), constraints, request.Mode);
    }

    private static OptimizationConstraint ValidateConstraint(SimulationProject project, OptimizationConstraint constraint)
    {
        ArgumentNullException.ThrowIfNull(constraint);
        ArgumentNullException.ThrowIfNull(constraint.Measure);
        if (!double.IsFinite(constraint.Limit) || !Enum.IsDefined(constraint.Relation))
            throw new ArgumentException("Usa un límite finito y elige si es mínimo o máximo.");
        var measure = constraint.Measure;
        var valid = measure.Kind switch
        {
            ScenarioMeasureKind.Measure => project.Measures.Any(item =>
                string.Equals(item.Name, measure.NodeId, StringComparison.OrdinalIgnoreCase)),
            ScenarioMeasureKind.Milestone => project.Network.Milestones.Any(item =>
                string.Equals(item.Name, measure.NodeId, StringComparison.OrdinalIgnoreCase)),
            _ => measure.NodeId is null && ScenarioMeasure.Plant.Any(item => item.Kind == measure.Kind)
        };
        if (!valid) throw new ArgumentException($"El indicador «{measure.Label}» no está disponible como restricción.");
        return constraint;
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

    private sealed class Search(SimulationProject project, Prepared request, int budget,
        IProgress<OptimizationProgress>? progress, CancellationToken cancellationToken)
    {
        private readonly Axis[] _axes = request.Axes;
        private readonly ScenarioMeasure _objective = request.Objective;
        private readonly bool _higher = request.Objective.HigherIsBetter == true;
        private readonly List<OptimizationTrial> _trials = [];
        // Every point visited: its trial, or null when the model does not admit it.
        private readonly Dictionary<string, OptimizationTrial?> _visited = new(StringComparer.Ordinal);
        private int _skipped;
        private OptimizationStatus _status = OptimizationStatus.Completed;
        private string? _error;

        private double GridSize => request.Mode == OptimizationMode.Grid
            ? _axes.Aggregate(1d, (product, axis) => product * axis.Values.Count) : 0;

        internal async Task<OptimizationResult> RunAsync()
        {
            var exhaustive = request.Mode == OptimizationMode.Grid && GridSize <= budget;
            if (request.Mode == OptimizationMode.Adaptive) await AdaptiveSearchAsync();
            else if (exhaustive)
            {
                foreach (var point in EditorDocument.Combinations(_axes.Select(axis => axis.Values).ToArray()))
                    if (!await TryAsync(point, (int)GridSize)) break;
            }
            else await PatternSearchAsync();
            return Select(exhaustive);
        }

        private async Task AdaptiveSearchAsync()
        {
            var bounds = _axes.Select(axis => axis.Bounds!).ToArray();
            var current = _axes.Select((axis, i) => bounds[i].Clamp(axis.Parameter.Read(project.Network))).ToArray();
            if (!await TryAsync(current, budget) ||
                !await TryAsync(bounds.Select(axis => axis.From).ToArray(), budget) ||
                !await TryAsync(bounds.Select(axis => axis.To).ToArray(), budget)) return;

            // Alternate a global probe with a local probe near the best feasible point. The
            // attempt limit also terminates a search in a small integer domain after repeats.
            var best = current;
            foreach (var tested in _visited.Values)
                if (tested is not null)
                {
                    var point = _axes.Select(axis => tested.Values[axis.Parameter.Name]).ToArray();
                    if (Better(point, best)) best = point;
                }
            var local = 0;
            for (var probe = 1; probe <= budget * 8 && _trials.Count < budget; probe++)
            {
                var global = bounds.Select((axis, i) => axis.Sample(AdaptiveOptimizationAxis.Fraction(probe, i))).ToArray();
                if (!await TryAsync(global, budget)) return;
                if (Better(global, best)) best = global;
                if (_visited.GetValueOrDefault(Key(best)) is not { Violations.Count: 0 }) continue;

                var index = local / 2 % bounds.Length;
                var direction = local % 2 == 0 ? -1 : 1;
                var scale = Math.Pow(0.5, 1 + local / (2 * bounds.Length));
                var nearby = (double[])best.Clone();
                nearby[index] = bounds[index].Refine(best[index], scale, direction);
                local++;
                if (!await TryAsync(nearby, budget)) return;
                if (Better(nearby, best)) best = nearby;
            }
        }

        private async Task PatternSearchAsync()
        {
            var current = _axes.Select(axis => Nearest(axis.Values, axis.Parameter.Read(project.Network))).ToArray();
            var initial = Point(current);
            if (!await TryAsync(initial, budget)) return;
            if (_visited[Key(initial)] is null)
            {
                _status = OptimizationStatus.Faulted;
                _error = $"La combinación de partida «{Name(initial)}» no es válida en el modelo. Ajusta los rangos.";
                return;
            }
            while (_trials.Count < budget)
            {
                var best = current;
                for (var axis = 0; axis < _axes.Length && _trials.Count < budget; axis++)
                    foreach (var direction in (int[])[-1, 1])
                    {
                        var neighbour = (int[])current.Clone();
                        neighbour[axis] += direction;
                        if (neighbour[axis] < 0 || neighbour[axis] >= _axes[axis].Values.Count) continue;
                        var point = Point(neighbour);
                        if (!await TryAsync(point, budget)) return;
                        if (Better(point, Point(best))) best = neighbour;
                        if (_trials.Count >= budget) break;
                    }
                if (ReferenceEquals(best, current)) return;
                current = best;
            }
        }

        /// <summary>Runs the point unless it was visited; false when the search must stop (cancelled, failed or out of budget).</summary>
        private async Task<bool> TryAsync(double[] point, int limit)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                _status = OptimizationStatus.Cancelled;
                return false;
            }
            var key = Key(point);
            if (_visited.ContainsKey(key)) return true;
            if (_trials.Count >= budget) return false;
            var name = Name(point);
            var values = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < _axes.Length; i++) values[_axes[i].Parameter.Name] = point[i];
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
            var violations = request.Constraints.Select(constraint =>
                new ConstraintViolation(constraint, ScenarioComparison.EstimateOf(experiment, constraint.Measure).Mean))
                .Where(item => !double.IsFinite(item.Mean) || (item.Constraint.Relation == ConstraintRelation.AtLeast
                    ? item.Mean < item.Constraint.Limit : item.Mean > item.Constraint.Limit)).ToArray();
            var trial = new OptimizationTrial(_trials.Count + 1, name, values, experiment, ScenarioComparison.EstimateOf(experiment, _objective))
            { Violations = Array.AsReadOnly(violations) };
            _trials.Add(trial);
            _visited[key] = trial;
            return true;
        }

        /// <summary><paramref name="candidate"/> has a strictly better mean than <paramref name="incumbent"/>.</summary>
        private bool Better(double[] candidate, double[] incumbent)
        {
            var a = _visited.GetValueOrDefault(Key(candidate));
            var b = _visited.GetValueOrDefault(Key(incumbent));
            if (a is null) return false;
            if (b is null) return double.IsFinite(a.Objective.Mean);
            if (a.Violations.Count != b.Violations.Count) return a.Violations.Count < b.Violations.Count;
            var gap = a.Violations.Sum(ViolationGap).CompareTo(b.Violations.Sum(ViolationGap));
            if (gap != 0) return gap < 0;
            if (!double.IsFinite(a.Objective.Mean)) return false;
            if (!double.IsFinite(b.Objective.Mean)) return true;
            return _higher ? a.Objective.Mean > b.Objective.Mean : a.Objective.Mean < b.Objective.Mean;
        }

        private static double ViolationGap(ConstraintViolation violation)
        {
            // Normalization allows comparison across units and avoids overflow near double's limits.
            var mean = violation.Mean;
            if (!double.IsFinite(mean)) return 3;
            var limit = violation.Constraint.Limit;
            var scale = Math.Max(1, Math.Max(Math.Abs(mean), Math.Abs(limit)));
            return Math.Abs(mean / scale - limit / scale);
        }

        private OptimizationResult Select(bool exhaustive)
        {
            var replicated = project.Run.Replications > 1;
            var valued = _trials.Where(trial => trial.Violations.Count == 0 && double.IsFinite(trial.Objective.Mean)).ToArray();
            var best = valued.OrderBy(trial => _higher ? -trial.Objective.Mean : trial.Objective.Mean).ThenBy(trial => trial.Number).FirstOrDefault();
            var comparisons = Math.Max(1, valued.Length - 1);
            var level = 1 - (1 - OptimizationResult.JointConfidence) / (2 * comparisons);
            var trials = _trials.Select(trial =>
            {
                if (trial.Violations.Count > 0) return trial with { Verdict = TrialVerdict.Infeasible };
                if (best is null || !double.IsFinite(trial.Objective.Mean)) return trial with { Verdict = TrialVerdict.NoValue };
                if (ReferenceEquals(trial, best)) return trial with { Verdict = TrialVerdict.Best };
                var difference = PairedDifference(trial, best, level);
                var verdict = !replicated || !double.IsFinite(difference.HalfWidth) ? TrialVerdict.Undetermined
                    : (_higher ? difference.Mean + difference.HalfWidth < 0 : difference.Mean - difference.HalfWidth > 0) ? TrialVerdict.Worse
                    : TrialVerdict.NotDistinguishable;
                return trial with { Verdict = verdict, FromBest = difference };
            }).ToArray();
            return new OptimizationResult(_status, _objective, Array.AsReadOnly(trials))
            {
                Error = _error, GridSize = GridSize, Exhaustive = exhaustive && _status == OptimizationStatus.Completed,
                Skipped = _skipped, HasIntervals = replicated, Mode = request.Mode
            };
        }

        /// <summary>Replication k against replication k (same seeds); the half-width at <paramref name="level"/>.</summary>
        private Difference PairedDifference(OptimizationTrial trial, OptimizationTrial best, double level)
        {
            var differences = trial.Experiment.Replications.Zip(best.Experiment.Replications,
                (x, y) => _objective.ValueOf(x.Window) - _objective.ValueOf(y.Window)).Where(double.IsFinite).ToArray();
            if (differences.Length == 0) return new Difference(double.NaN, double.NaN, Paired: true);
            var mean = differences.Average();
            if (differences.Length < 2) return new Difference(mean, double.NaN, Paired: true);
            var variance = differences.Sum(value => (value - mean) * (value - mean)) / (differences.Length - 1);
            return new Difference(mean, StudentT.Quantile(level, differences.Length - 1) * Math.Sqrt(variance / differences.Length), Paired: true);
        }

        private double[] Point(int[] indexes) => indexes.Select((index, axis) => _axes[axis].Values[index]).ToArray();

        /// <summary>The grid value nearest <paramref name="value"/>; the lower one on a tie.</summary>
        private static int Nearest(IReadOnlyList<double> values, double value)
        {
            var best = 0;
            for (var i = 1; i < values.Count; i++)
                if (Math.Abs(values[i] - value) < Math.Abs(values[best] - value)) best = i;
            return best;
        }

        private static string Key(double[] point) => string.Join(",", point.Select(value =>
            (value == 0 ? 0 : value).ToString("R", CultureInfo.InvariantCulture)));

        private string Name(double[] point) => string.Join("; ", _axes.Select((axis, i) =>
            $"{axis.Parameter.Name} = {(point[i] == 0 ? 0 : point[i]).ToString("G", CultureInfo.InvariantCulture)}"));
    }
}
