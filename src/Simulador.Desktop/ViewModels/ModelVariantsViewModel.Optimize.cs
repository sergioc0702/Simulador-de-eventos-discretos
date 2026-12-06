using System.Globalization;
using System.Windows.Input;
using Simulador.Application;
using Simulador.Application.Analysis;
using Simulador.Application.Execution;

namespace Simulador.Desktop.ViewModels;

/// <summary>
/// «Optimizar»: searches the grid of the sweep for the best value of a measure with a direction and keeps
/// the best and those that cannot be told from it in Escenarios.
/// </summary>
internal sealed partial class ModelVariantsViewModel
{
    private ScenarioMeasure? _objective;
    private string _budget = OptimizationRequest.DefaultBudget.ToString(CultureInfo.InvariantCulture);
    private string _optimizeError = "", _optimizationSummary = "";

    public ICommand OptimizeCommand { get; }
    /// <summary>The measures with a direction: those of the plant, the project measures with a goal and the milestones.</summary>
    public IReadOnlyList<ScenarioMeasure> Objectives { get; private set; } = ScenarioMeasure.Plant;
    public ScenarioMeasure? Objective { get => _objective; set { if (value is not null) Set(ref _objective, value); } }
    public string Budget { get => _budget; set => Set(ref _budget, value ?? ""); }
    public string OptimizeError { get => _optimizeError; private set => Set(ref _optimizeError, value); }
    public string OptimizationSummary { get => _optimizationSummary; private set => Set(ref _optimizationSummary, value); }
    public IReadOnlyList<OptimizationRow> OptimizationRows { get; private set; } = [];
    public bool HasOptimization => OptimizationRows.Count > 0;

    private void RefreshObjectives(SimulationProject project)
    {
        IReadOnlyList<ScenarioMeasure> options =
        [
            .. ScenarioMeasure.Plant,
            .. project.Measures.Where(measure => measure.Goal != MeasureGoal.None)
                .Select(measure => new ScenarioMeasure(ScenarioMeasureKind.Measure, measure.Name) { Goal = measure.Goal }),
            .. project.Network.Milestones.Select(milestone => new ScenarioMeasure(ScenarioMeasureKind.Milestone, milestone.Name))
        ];
        if (options.SequenceEqual(Objectives) && _objective is not null) return;
        var previous = _objective;
        Objectives = options;
        Raise(nameof(Objectives));
        // A project measure with a goal is what the user cares about: it is the first choice.
        _objective = options.FirstOrDefault(option => option == previous)
            ?? options.FirstOrDefault(option => option.Kind == ScenarioMeasureKind.Measure) ?? options[0];
        Raise(nameof(Objective));
    }

    private void ClearOptimization()
    {
        OptimizeError = OptimizationSummary = "";
        Budget = OptimizationRequest.DefaultBudget.ToString(CultureInfo.InvariantCulture);
        OptimizationRows = [];
        Raise(nameof(OptimizationRows));
        Raise(nameof(HasOptimization));
    }

    internal async Task OptimizeAsync()
    {
        if (SweepParameter is null || _objective is not { } objective) return;
        OptimizationRequest request;
        try
        {
            if (!int.TryParse(Budget.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var budget))
                throw new ArgumentException($"Presupuesto: escribe un número entero entre 1 y {OptimizationRequest.MaxBudget}.");
            request = new OptimizationRequest(objective, ReadRanges(), budget);
        }
        catch (ArgumentException error)
        {
            OptimizeError = error.Message;
            return;
        }
        OptimizeError = "";
        var result = await _owner.OptimizeAsync(request, error => OptimizeError = error);
        if (result is not null) ShowOptimization(result);
    }

    internal void ShowOptimization(OptimizationResult result)
    {
        var measure = result.Objective;
        var selected = result.Selected;
        OptimizationRows = result.Trials.Select(trial => new OptimizationRow(trial.Number.ToString(CultureInfo.CurrentCulture), trial.Name,
            ResultsViewModel.Format(trial.Objective, measure.IsPercent, measure.Unit), FromBest(trial, measure), Verdict(trial.Verdict),
            selected.Contains(trial))).ToArray();
        OptimizationSummary = Describe(result);
        Raise(nameof(OptimizationRows));
        Raise(nameof(HasOptimization));
    }

    private static string FromBest(OptimizationTrial trial, ScenarioMeasure measure)
    {
        if (trial.FromBest is not { } difference) return trial.Verdict == TrialVerdict.Best ? "—" : "";
        var text = ResultsViewModel.Format(new Estimate(difference.Mean, difference.HalfWidth, 2), measure.IsPercent, measure.Unit);
        return "Δ " + (difference.Mean > 0 ? "+" : "") + text;
    }

    private static string Verdict(TrialVerdict verdict) => verdict switch
    {
        TrialVerdict.Best => "La mejor",
        TrialVerdict.NotDistinguishable => "No se distingue",
        TrialVerdict.Worse => "Peor",
        TrialVerdict.Undetermined => "Sin intervalo",
        _ => "Sin valor"
    };

    private static string Describe(OptimizationResult result)
    {
        var tried = result.Trials.Count;
        var grid = result.GridSize.ToString("N0", CultureInfo.CurrentCulture);
        var how = result.Exhaustive ? $"todas las {grid} de la rejilla" : $"{tried:N0} de {grid} por búsqueda de patrones";
        var skipped = result.Skipped > 0 ? $" ({result.Skipped:N0} no válidas para el modelo)" : "";
        var head = result.Status switch
        {
            OptimizationStatus.Cancelled => $"Cancelada: {tried:N0} combinaciones probadas{skipped}.",
            OptimizationStatus.Faulted => $"Detenida: {result.Error}",
            _ => $"Probadas {how}{skipped}."
        };
        if (result.Best is not { } best) return head + " Ninguna combinación dio un valor de la medida.";
        var value = ResultsViewModel.Format(best.Objective, result.Objective.IsPercent, result.Objective.Unit);
        var group = !result.HasIntervals ? " Con una réplica no hay intervalos: sube las réplicas para saber cuáles se distinguen."
            : result.Selected.Count > 1 ? $" {result.Selected.Count - 1:N0} no se distinguen de la mejor (intervalos pareados de Bonferroni, 95 % conjunto)."
            : " Todas las demás son claramente peores (intervalos pareados de Bonferroni, 95 % conjunto).";
        return $"{head} La mejor: «{best.Name}», {result.Objective.Label} = {value}.{group}";
    }
}

/// <summary>A combination the optimizer tried; <see cref="IsSelected"/> marks those kept in Escenarios.</summary>
internal sealed record OptimizationRow(string Number, string Name, string Objective, string FromBest, string Verdict, bool IsSelected);
