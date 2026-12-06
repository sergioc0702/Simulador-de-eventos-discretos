using System.Collections.ObjectModel;
using System.Windows.Input;
using Simulador.Application;
using Simulador.Application.Analysis;
using Simulador.Application.Editing;
using Simulador.Application.Execution;
using Simulador.Desktop.Commands;

namespace Simulador.Desktop.ViewModels;

internal sealed partial class ModelVariantsViewModel
{
    private static readonly OptimizationMethodOption[] Methods =
        [new(OptimizationMode.Grid, "Rejilla"), new(OptimizationMode.Adaptive, "Adaptativa sin rejilla")];
    private OptimizationMethodOption _searchMethod = Methods[0];

    public IReadOnlyList<OptimizationMethodOption> SearchMethods => Methods;
    public OptimizationMethodOption SearchMethod { get => _searchMethod; set { if (value is not null) Set(ref _searchMethod, value); } }
    public ICommand AddConstraintCommand { get; }
    public ObservableCollection<OptimizationConstraintRow> Constraints { get; } = [];
    public IReadOnlyList<ScenarioMeasure> ConstraintMeasures { get; private set; } = ScenarioMeasure.Plant;
    public IReadOnlyList<ConstraintRelationOption> ConstraintRelations { get; } =
        [new(ConstraintRelation.AtLeast, "Mínimo (≥)"), new(ConstraintRelation.AtMost, "Máximo (≤)")];

    private void AddConstraint()
    {
        var row = new OptimizationConstraintRow(ConstraintMeasures[0], ConstraintRelations[0], row => Constraints.Remove(row));
        Constraints.Add(row);
    }

    private void RefreshConstraintMeasures(SimulationProject project)
    {
        IReadOnlyList<ScenarioMeasure> options =
        [
            .. ScenarioMeasure.Plant,
            .. project.Measures.Select(measure => new ScenarioMeasure(ScenarioMeasureKind.Measure, measure.Name)),
            .. project.Network.Milestones.Select(milestone => new ScenarioMeasure(ScenarioMeasureKind.Milestone, milestone.Name))
        ];
        if (options.SequenceEqual(ConstraintMeasures)) return;
        var previous = Constraints.Select(row => row.Measure).ToArray();
        ConstraintMeasures = options;
        Raise(nameof(ConstraintMeasures));
        for (var i = 0; i < Constraints.Count; i++)
            Constraints[i].Measure = options.FirstOrDefault(option => option.Kind == previous[i]?.Kind && option.NodeId == previous[i]?.NodeId);
    }

    private OptimizationConstraint[] ReadConstraints() => Constraints.Select((row, i) =>
        new OptimizationConstraint(row.Measure ?? throw new ArgumentException($"Elige el indicador de la restricción {i + 1}."),
            row.Relation.Relation, EditorNumber.Real(row.Limit, $"Límite de la restricción {i + 1}"))).ToArray();
}

internal sealed record OptimizationMethodOption(OptimizationMode Mode, string Label);
internal sealed record ConstraintRelationOption(ConstraintRelation Relation, string Label);

internal sealed class OptimizationConstraintRow : ObservableObject
{
    private ScenarioMeasure? _measure;
    private ConstraintRelationOption _relation;
    private string _limit = "";

    public OptimizationConstraintRow(ScenarioMeasure measure, ConstraintRelationOption relation, Action<OptimizationConstraintRow> remove)
    {
        _measure = measure;
        _relation = relation;
        RemoveCommand = new RelayCommand(() => remove(this));
    }

    public ScenarioMeasure? Measure { get => _measure; set => Set(ref _measure, value); }
    public ConstraintRelationOption Relation { get => _relation; set { if (value is not null) Set(ref _relation, value); } }
    public string Limit { get => _limit; set => Set(ref _limit, value ?? ""); }
    public ICommand RemoveCommand { get; }
}
