using System.Globalization;
using System.Windows.Input;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Desktop.Commands;

namespace Simulador.Desktop.ViewModels;

internal sealed partial class ModelVariantsViewModel : ObservableObject
{
    private readonly MainViewModel _owner;
    private SimulationProject? _displayed;
    private ModelScenario? _selected;
    private string _name = "";
    private bool _refreshing;

    public ModelVariantsViewModel(MainViewModel owner)
    {
        _owner = owner;
        NewCommand = new RelayCommand(() => Load(null), () => !owner.IsBusy && CanChooseVariant && Selected is not null);
        DiscardCommand = new RelayCommand(() => Load(Selected), () => !owner.IsBusy && HasDraft);
        SaveCommand = new RelayCommand(Save, () => !owner.IsBusy && HasDraft && !string.IsNullOrWhiteSpace(Name));
        RemoveCommand = new RelayCommand(Remove, () => !owner.IsBusy && CanChooseVariant && Selected is not null);
        RunBaseCommand = new AsyncCommand(() => owner.RunVariantAsync(null), () => !owner.IsBusy && CanChooseVariant, owner.ShowError);
        RunCommand = new AsyncCommand(() => owner.RunVariantAsync(Selected), () => !owner.IsBusy && CanChooseVariant && Selected is not null, owner.ShowError);
        RunAllCommand = new AsyncCommand(owner.RunAllVariantsAsync, () => !owner.IsBusy && CanChooseVariant, owner.ShowError);
        GenerateCommand = new RelayCommand(GenerateSweep, () => !owner.IsBusy && CanChooseVariant && SweepParameter is not null);
        AddAxisCommand = new RelayCommand(AddAxis, () => !owner.IsBusy && CanAddAxis);
        AddConstraintCommand = new RelayCommand(AddConstraint, () => !owner.IsBusy);
        OptimizeCommand = new AsyncCommand(OptimizeAsync, () => !owner.IsBusy && SweepParameter is not null && Objective is not null, owner.ShowError);
        Refresh(reset: true);
    }

    public IReadOnlyList<ModelScenario> Items { get; private set; } = [];
    public IReadOnlyList<VariantParameterRow> Rows { get; private set; } = [];
    public ICommand NewCommand { get; }
    public ICommand DiscardCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand RunBaseCommand { get; }
    public ICommand RunCommand { get; }
    public ICommand RunAllCommand { get; }

    public ModelScenario? Selected
    {
        get => _selected;
        set { if (!_refreshing && CanChooseVariant && !ReferenceEquals(_selected, value)) Load(value); }
    }

    public string Name
    {
        get => _name;
        set { if (Set(ref _name, value ?? "")) DraftChanged(); }
    }

    public bool HasDraft => Name != (Selected?.Name ?? "") || Rows.Any(row => row.Value != SavedValue(Selected, row.Name));
    public bool CanChooseVariant => !HasDraft;

    internal void Refresh(bool reset = false)
    {
        var project = _owner.Project;
        RefreshObjectives(project);
        RefreshConstraintMeasures(project);
        if (reset) ClearOptimization();
        if (!reset && _displayed is { } previous && ReferenceEquals(project.Network, previous.Network)
            && ReferenceEquals(project.Parameters, previous.Parameters) && ReferenceEquals(project.Variants, previous.Variants)) return;
        _displayed = project;
        RefreshSweep(project, reset);
        var selected = reset ? null : project.Variants.FirstOrDefault(item => item.Name == Selected?.Name);
        var keepDraft = !reset && (ReferenceEquals(selected, Selected) ||
            HasDraft && selected is not null && Selected is { } previousVariant && previousVariant.Name == selected.Name
            && HaveSameSavedValues(previousVariant, selected, project.Parameters));
        var draft = keepDraft ? Rows.ToDictionary(row => row.Target, row => row.Value) : null;
        _refreshing = true;
        try
        {
            if (!ReferenceEquals(Items, project.Variants))
            {
                Items = project.Variants;
                Raise(nameof(Items));
            }
            _selected = selected;
            Raise(nameof(Selected));
            if (!keepDraft) Name = selected?.Name ?? "";
            SetRows(project, draft);
        }
        finally { _refreshing = false; }
    }

    private void Load(ModelScenario? scenario)
    {
        _selected = scenario;
        Raise(nameof(Selected));
        Name = scenario?.Name ?? "";
        SetRows(_owner.Project);
    }

    private bool HaveSameSavedValues(ModelScenario previous, ModelScenario current, IReadOnlyList<ModelParameter> parameters)
    {
        var names = Rows.ToDictionary(row => row.Target, row => row.Name);
        return parameters.All(parameter =>
            (names.TryGetValue(new ParameterTarget(parameter.NodeId, parameter.Field), out var oldName) ? SavedValue(previous, oldName) : "")
            == SavedValue(current, parameter.Name));
    }

    private void SetRows(SimulationProject project, Dictionary<ParameterTarget, string>? draft = null)
    {
        foreach (var row in Rows) row.PropertyChanged -= RowChanged;
        Rows = project.Parameters.Select(parameter =>
        {
            var target = new ParameterTarget(parameter.NodeId, parameter.Field);
            return new VariantParameterRow(target, parameter.Name, Format(project.GetParameterValue(parameter.Name)),
                draft?.GetValueOrDefault(target) ?? SavedValue(Selected, parameter.Name));
        }).ToArray();
        foreach (var row in Rows) row.PropertyChanged += RowChanged;
        Raise(nameof(Rows));
        DraftChanged();
    }

    private void Save()
    {
        var name = Name.Trim();
        var previousName = Selected?.Name;
        var rows = Rows;
        if (_owner.EditProjectFromPanel(editor =>
        {
            var values = rows.Where(row => !string.IsNullOrWhiteSpace(row.Value)).ToDictionary(row => row.Name,
                row => ParameterItem.ParseValue(row.Value, row.Name, row.Target.Field), StringComparer.OrdinalIgnoreCase);
            editor.SaveVariant(previousName, new ModelScenario(name, values));
        }, "Variante guardada."))
        {
            if (previousName is not null && !string.Equals(previousName, name, StringComparison.Ordinal))
                _owner.Scenarios.RenameVariant(previousName, name);
            Load(Items.Single(item => item.Name == name));
        }
    }

    private void Remove()
    {
        if (Selected is { } scenario && _owner.EditProjectFromPanel(editor => editor.RemoveVariant(scenario.Name), "Variante eliminada."))
        {
            _owner.Scenarios.DetachVariant(scenario.Name);
            Load(null);
        }
    }

    private void RowChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e) => DraftChanged();

    private void DraftChanged()
    {
        Raise(nameof(HasDraft));
        Raise(nameof(CanChooseVariant));
        CommandManager.InvalidateRequerySuggested();
    }

    private static string SavedValue(ModelScenario? scenario, string name) =>
        scenario is not null && scenario.Values.TryGetValue(name, out var value) ? Format(value) : "";

    private static string Format(double value) => value.ToString("G", CultureInfo.InvariantCulture);
}

internal sealed class VariantParameterRow(ParameterTarget target, string name, string baseValue, string value) : ObservableObject
{
    private string _value = value;
    public ParameterTarget Target { get; } = target;
    public string Name { get; } = name;
    public string BaseValue { get; } = baseValue;
    public string Value { get => _value; set => Set(ref _value, value ?? ""); }
}
