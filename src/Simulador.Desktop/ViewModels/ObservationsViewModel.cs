using System.Collections.ObjectModel;
using System.Windows.Input;
using Simulador.Application;
using Simulador.Desktop.Commands;
using Simulador.Model;

namespace Simulador.Desktop.ViewModels;

/// <summary>
/// The «Medidas» tab: the project measures and the milestones of the plant, edited as drafts and saved as
/// one undoable step each. A draft survives other edits of the model; undoing a saved change reloads it.
/// </summary>
internal sealed class ObservationsViewModel : ObservableObject
{
    public static IReadOnlyList<string> GoalOptions { get; } = ["Ninguno", "Maximizar", "Minimizar"];
    /// <summary><see cref="GoalOptions"/> for bindings.</summary>
    public IReadOnlyList<string> Goals => GoalOptions;

    private readonly MainViewModel _owner;
    private IReadOnlyList<ProjectMeasure> _shownMeasures = [];
    private IReadOnlyList<MilestoneDefinition> _shownMilestones = [];
    private string _measuresError = "", _milestonesError = "";

    public ObservationsViewModel(MainViewModel owner)
    {
        _owner = owner;
        AddMeasureCommand = new RelayCommand(AddMeasure, () => !owner.IsBusy && Measures.Count < ProjectMeasure.MaxCount);
        SaveMeasuresCommand = new RelayCommand(SaveMeasures, () => !owner.IsBusy && HasMeasureDraft);
        DiscardMeasuresCommand = new RelayCommand(() => LoadMeasures(_owner.Project.Measures), () => !owner.IsBusy && HasMeasureDraft);
        AddMilestoneCommand = new RelayCommand(AddMilestone, () => !owner.IsBusy && Milestones.Count < MilestoneDefinition.MaxCount && NodeIds.Count >= 2);
        SaveMilestonesCommand = new RelayCommand(SaveMilestones, () => !owner.IsBusy && HasMilestoneDraft);
        DiscardMilestonesCommand = new RelayCommand(() => LoadMilestones(_owner.Project.Network.Milestones), () => !owner.IsBusy && HasMilestoneDraft);
        Refresh(reset: true);
    }

    public ObservableCollection<MeasureRow> Measures { get; } = [];
    public ObservableCollection<MilestoneRow> Milestones { get; } = [];
    /// <summary>Elements a milestone may start or end at.</summary>
    public IReadOnlyList<string> NodeIds { get; private set; } = [];
    public ICommand AddMeasureCommand { get; }
    public ICommand SaveMeasuresCommand { get; }
    public ICommand DiscardMeasuresCommand { get; }
    public ICommand AddMilestoneCommand { get; }
    public ICommand SaveMilestonesCommand { get; }
    public ICommand DiscardMilestonesCommand { get; }
    public string MeasuresError { get => _measuresError; private set => Set(ref _measuresError, value); }
    public string MilestonesError { get => _milestonesError; private set => Set(ref _milestonesError, value); }

    public bool HasMeasureDraft => !ReadMeasures().SequenceEqual(_shownMeasures);
    public bool HasMilestoneDraft => !ReadMilestones().SequenceEqual(_shownMilestones);

    internal void Refresh(bool reset = false)
    {
        var project = _owner.Project;
        var ids = project.Network.Nodes.Where(node => Model.Expressions.TriggerDefinition.SupportsEnter(node)).Select(node => node.Id).ToArray();
        if (!ids.SequenceEqual(NodeIds))
        {
            NodeIds = Array.AsReadOnly(ids);
            Raise(nameof(NodeIds));
        }
        if (reset || !project.Measures.SequenceEqual(_shownMeasures)) LoadMeasures(project.Measures);
        if (reset || !project.Network.Milestones.SequenceEqual(_shownMilestones)) LoadMilestones(project.Network.Milestones);
    }

    private void LoadMeasures(IReadOnlyList<ProjectMeasure> measures)
    {
        _shownMeasures = measures;
        Measures.Clear();
        foreach (var measure in measures) Measures.Add(new MeasureRow(this, measure.Name, measure.Expression, GoalOptions[(int)measure.Goal]));
        MeasuresError = "";
        DraftChanged();
    }

    private void LoadMilestones(IReadOnlyList<MilestoneDefinition> milestones)
    {
        _shownMilestones = milestones;
        Milestones.Clear();
        foreach (var milestone in milestones) Milestones.Add(new MilestoneRow(this, milestone.Name, milestone.FromId, milestone.ToId));
        MilestonesError = "";
        DraftChanged();
    }

    private void AddMeasure()
    {
        Measures.Add(new MeasureRow(this, FreeName("medida", Measures.Select(row => row.Name)), "salidas_hora", GoalOptions[1]));
        DraftChanged();
    }

    private void AddMilestone()
    {
        var from = NodeIds.FirstOrDefault(id => _owner.Project.Network.Nodes.First(node => node.Id == id) is not SinkNodeDefinition) ?? NodeIds[0];
        var to = NodeIds.LastOrDefault(id => id != from) ?? from;
        Milestones.Add(new MilestoneRow(this, FreeName("hito", Milestones.Select(row => row.Name)), from, to));
        DraftChanged();
    }

    internal void Remove(MeasureRow row)
    {
        Measures.Remove(row);
        DraftChanged();
    }

    internal void Remove(MilestoneRow row)
    {
        Milestones.Remove(row);
        DraftChanged();
    }

    private void SaveMeasures()
    {
        var measures = ReadMeasures();
        MeasuresError = _owner.EditProjectFromPanel(editor => editor.SetMeasures(measures),
            measures.Count == 0 ? "Medidas quitadas." : "Medidas guardadas: se calculan en la próxima corrida.", out var error)
            ? "" : error ?? "";
    }

    private void SaveMilestones()
    {
        var milestones = ReadMilestones();
        MilestonesError = _owner.EditProjectFromPanel(editor => editor.SetMilestones(milestones),
            milestones.Count == 0 ? "Hitos quitados." : "Hitos guardados: se miden en la próxima corrida.", out var error)
            ? "" : error ?? "";
    }

    private IReadOnlyList<ProjectMeasure> ReadMeasures() => Measures.Select(row =>
        new ProjectMeasure(row.Name.Trim(), row.Expression, (MeasureGoal)Math.Max(0, GoalOptions.ToList().IndexOf(row.Goal)))).ToArray();

    private IReadOnlyList<MilestoneDefinition> ReadMilestones() => Milestones.Select(row =>
        new MilestoneDefinition(row.Name.Trim(), row.From ?? "", row.To ?? "")).ToArray();

    internal void DraftChanged()
    {
        Raise(nameof(HasMeasureDraft));
        Raise(nameof(HasMilestoneDraft));
        CommandManager.InvalidateRequerySuggested();
    }

    private static string FreeName(string prefix, IEnumerable<string> taken)
    {
        var names = taken.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var number = 1;
        while (names.Contains($"{prefix}{number}")) number++;
        return $"{prefix}{number}";
    }
}

internal sealed class MeasureRow : ObservableObject
{
    private readonly ObservationsViewModel _owner;
    private string _name, _expression, _goal;

    public MeasureRow(ObservationsViewModel owner, string name, string expression, string goal)
    {
        (_owner, _name, _expression, _goal) = (owner, name, expression, goal);
        RemoveCommand = new RelayCommand(() => owner.Remove(this));
    }

    public string Name { get => _name; set { if (Set(ref _name, value ?? "")) _owner.DraftChanged(); } }
    public string Expression { get => _expression; set { if (Set(ref _expression, value ?? "")) _owner.DraftChanged(); } }
    public string Goal { get => _goal; set { if (Set(ref _goal, value ?? ObservationsViewModel.GoalOptions[0])) _owner.DraftChanged(); } }
    public ICommand RemoveCommand { get; }
}

internal sealed class MilestoneRow : ObservableObject
{
    private readonly ObservationsViewModel _owner;
    private string _name;
    private string? _from, _to;

    public MilestoneRow(ObservationsViewModel owner, string name, string from, string to)
    {
        (_owner, _name, _from, _to) = (owner, name, from, to);
        RemoveCommand = new RelayCommand(() => owner.Remove(this));
    }

    public string Name { get => _name; set { if (Set(ref _name, value ?? "")) _owner.DraftChanged(); } }
    public string? From { get => _from; set { if (Set(ref _from, value)) _owner.DraftChanged(); } }
    public string? To { get => _to; set { if (Set(ref _to, value)) _owner.DraftChanged(); } }
    public ICommand RemoveCommand { get; }
}
