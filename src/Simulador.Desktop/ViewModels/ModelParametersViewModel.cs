using System.Globalization;
using System.Windows.Input;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Desktop.Commands;

namespace Simulador.Desktop.ViewModels;

internal sealed class ModelParametersViewModel : ObservableObject
{
    private readonly MainViewModel _owner;
    private SimulationProject? _displayed;
    private ParameterItem? _selected;
    private ParameterTarget? _target;
    private string _name = "", _editName = "", _editGroup = "", _editDescription = "";
    private string _freeName = "", _freeValue = "0", _freeError = "";

    public ModelParametersViewModel(MainViewModel owner)
    {
        _owner = owner;
        ExposeCommand = new RelayCommand(Expose, () => !_owner.IsBusy && Target is not null && !string.IsNullOrWhiteSpace(Name));
        SaveDetailsCommand = new RelayCommand(SaveDetails, () => !_owner.IsBusy && Selected is not null && !string.IsNullOrWhiteSpace(EditName));
        RemoveCommand = new RelayCommand(Remove, () => !_owner.IsBusy && Selected is not null);
        AddFreeCommand = new RelayCommand(AddFree, () => !_owner.IsBusy && !string.IsNullOrWhiteSpace(FreeName));
        Refresh();
    }

    public ICommand AddFreeCommand { get; }

    /// <summary>Name of a new free value, read in expressions as <c>parametro.nombre</c>.</summary>
    public string FreeName
    {
        get => _freeName;
        set { if (Set(ref _freeName, value ?? "")) { FreeError = ""; CommandManager.InvalidateRequerySuggested(); } }
    }
    public string FreeValue { get => _freeValue; set { if (Set(ref _freeValue, value ?? "")) FreeError = ""; } }
    public string FreeError { get => _freeError; private set => Set(ref _freeError, value); }

    private void AddFree()
    {
        var (name, text) = (FreeName.Trim(), FreeValue);
        if (!_owner.EditProjectFromPanel(editor => editor.AddFreeParameter(name, ParameterItem.ParseValue(text, name, ModelParameterField.Value)),
            $"Valor libre agregado. Úsalo en las expresiones como parametro.{name}.", out var editError))
        {
            FreeError = editError ?? "";
            return;
        }
        Selected = Items.Single(item => item.Name == name);
        FreeName = "";
        FreeValue = "0";
    }

    public IReadOnlyList<ParameterItem> Items { get; private set; } = [];
    public IReadOnlyList<ParameterTarget> AvailableTargets { get; private set; } = [];
    public ICommand ExposeCommand { get; }
    public ICommand SaveDetailsCommand { get; }
    public ICommand RemoveCommand { get; }

    public string Name
    {
        get => _name;
        set { if (Set(ref _name, value)) CommandManager.InvalidateRequerySuggested(); }
    }

    public string EditName
    {
        get => _editName;
        set { if (Set(ref _editName, value)) CommandManager.InvalidateRequerySuggested(); }
    }
    public string EditGroup { get => _editGroup; set => Set(ref _editGroup, value); }
    public string EditDescription { get => _editDescription; set => Set(ref _editDescription, value); }
    public bool HasSelection => Selected is not null;

    public string TargetPreview
    {
        get
        {
            if (Target is not { } target) return "";
            var node = _owner.Project.Network.Nodes.FirstOrDefault(item => item.Id == target.NodeId);
            if (node is null || !ModelParameter.FieldsFor(node).Contains(target.Field)) return "";
            var value = new ModelParameter("", target.NodeId, target.Field).Read(node);
            return $"Valor actual: {ParameterItem.Format(value)} {ModelParameter.Unit(target.Field)}";
        }
    }

    public string RemovalImpact
    {
        get
        {
            if (Selected is not { } row) return "";
            var names = _owner.Project.Variants.Where(variant => variant.Values.ContainsKey(row.Name)).Select(variant => variant.Name).ToArray();
            return names.Length == 0 ? "" : $"Si quitas este parámetro, se quitarán sus valores alternativos en: {string.Join(", ", names)}.";
        }
    }

    public ParameterTarget? Target
    {
        get => _target;
        set
        {
            if (!Set(ref _target, value)) return;
            Raise(nameof(TargetPreview));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public ParameterItem? Selected
    {
        get => _selected;
        set
        {
            if (!Set(ref _selected, value)) return;
            LoadDetails();
            Raise(nameof(HasSelection));
            Raise(nameof(RemovalImpact));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    internal void Refresh()
    {
        var project = _owner.Project;
        if (_displayed is { } previous && ReferenceEquals(project.Network, previous.Network)
            && ReferenceEquals(project.Parameters, previous.Parameters) && ReferenceEquals(project.Variants, previous.Variants)) return;
        _displayed = project;
        Raise(nameof(RemovalImpact));
        Raise(nameof(TargetPreview));
        var nodes = project.Network.Nodes;
        var used = project.Parameters.Select(parameter => (parameter.NodeId, parameter.Field)).ToHashSet();
        // The properties offered since the first version come first, so the usual choice stays on top.
        var targets = nodes.SelectMany(node => ModelParameter.FieldsFor(node).Select(field => new ParameterTarget(node.Id, field)))
            .Where(target => !used.Contains((target.NodeId, target.Field)))
            .OrderBy(target => target.Field is ModelParameterField.OperatorCount or ModelParameterField.ConveyorSpeed
                or ModelParameterField.ProcessingTime ? 0 : 1)
            .ToList();

        if (!AvailableTargets.SequenceEqual(targets))
        {
            var target = Target;
            AvailableTargets = targets.AsReadOnly();
            Raise(nameof(AvailableTargets));
            Target = targets.FirstOrDefault(item => item == target) ?? targets.FirstOrDefault();
        }

        var items = ReadItems(project);
        if (Items.SequenceEqual(items)) return;
        var selectedTarget = Selected?.Target;
        Items = Array.AsReadOnly(items);
        Raise(nameof(Items));
        Selected = items.FirstOrDefault(item => item.Target == selectedTarget) ?? items.FirstOrDefault();
    }

    private ParameterItem[] ReadItems(SimulationProject project)
    {
        if (project.Parameters.Count == 0) return [];
        var previous = Items.ToDictionary(item => item.Target);
        return project.Parameters.Select(parameter =>
        {
            var target = new ParameterTarget(parameter.NodeId, parameter.Field);
            var value = parameter.Read(project.Network);
            if (!previous.TryGetValue(target, out var row) || row.Parameter != parameter)
                return new ParameterItem(_owner, parameter, target, value);
            row.SyncValue(value);
            return row;
        }).ToArray();
    }

    internal void ResetDraft()
    {
        Name = "";
        FreeName = "";
        FreeValue = "0";
        Selected = Items.FirstOrDefault();
        foreach (var row in Items) row.ResetDraft();
        LoadDetails();
        Target = AvailableTargets.FirstOrDefault();
    }

    private void Expose()
    {
        if (Target is not { } target) return;
        var name = Name.Trim();
        if (!_owner.EditProjectFromPanel(editor => editor.ExposeParameter(name, target.NodeId, target.Field), "Parámetro agregado.")) return;
        Selected = Items.Single(item => item.Name == name);
        Name = "";
    }

    private void SaveDetails()
    {
        if (Selected is not { } item) return;
        var (name, group, description) = (EditName, EditGroup, EditDescription);
        if (_owner.EditProjectFromPanel(editor => editor.UpdateParameter(item.Name, name, description, group), "Detalles del parámetro guardados."))
            LoadDetails();
    }

    private void LoadDetails()
    {
        EditName = Selected?.Name ?? "";
        EditGroup = Selected?.Parameter.Group ?? "";
        EditDescription = Selected?.Parameter.Description ?? "";
    }

    private void Remove()
    {
        if (Selected is { } item)
            _owner.EditProjectFromPanel(editor => editor.RemoveParameter(item.Name), "Parámetro quitado. El elemento conserva su valor.");
    }
}

internal sealed record ParameterTarget(string NodeId, ModelParameterField Field)
{
    public string Label => $"{NodeId} · {ModelParameter.FieldLabel(Field)}";
    /// <summary>What the «Vinculado a» column shows: the element, or how expressions read a free value.</summary>
    public string Link => Field == ModelParameterField.Value ? $"parametro.{NodeId}" : NodeId;
}

internal sealed class ParameterItem : ObservableObject
{
    private readonly MainViewModel _owner;
    private string _draftValue;
    private string _error = "";

    public ParameterItem(MainViewModel owner, ModelParameter parameter, ParameterTarget target, double value)
    {
        _owner = owner;
        Parameter = parameter;
        Target = target;
        Value = value;
        _draftValue = Format(value);
        ApplyCommand = new RelayCommand(Apply, () => !_owner.IsBusy && DraftValue != Format(Value));
        LocateCommand = new RelayCommand(() => _owner.FocusParameterElement(Target.NodeId), () => !_owner.IsBusy && !parameter.IsFree);
    }

    public ModelParameter Parameter { get; }
    public ParameterTarget Target { get; }
    public string Name => Parameter.Name;
    public string? Group => Parameter.Group;
    public string Unit => ModelParameter.Unit(Target.Field);
    public string PropertyLabel => ModelParameter.FieldLabel(Target.Field);
    public double Value { get; private set; }
    public ICommand ApplyCommand { get; }
    public ICommand LocateCommand { get; }
    public string Error { get => _error; private set => Set(ref _error, value); }

    public string DraftValue
    {
        get => _draftValue;
        set
        {
            if (!Set(ref _draftValue, value ?? "")) return;
            Error = "";
            CommandManager.InvalidateRequerySuggested();
        }
    }

    internal void ResetDraft()
    {
        DraftValue = Format(Value);
        Error = "";
    }

    internal void SyncValue(double value)
    {
        if (Value == value) return;
        Value = value;
        ResetDraft();
    }

    private void Apply()
    {
        var text = DraftValue;
        var field = Target.Field;
        if (_owner.EditProjectFromPanel(editor => editor.SetParameterValue(Name, ParseValue(text, Name, field)),
            "Valor del parámetro aplicado.", out var editError))
        {
            DraftValue = Format(_owner.Project.GetParameterValue(Name));
            Error = "";
        }
        else Error = editError ?? "";
    }

    internal static string Format(double value) => value.ToString("G", CultureInfo.InvariantCulture);

    /// <summary>Free values may be negative; element properties may not.</summary>
    internal static double ParseValue(string text, string label, ModelParameterField field)
    {
        if (field != ModelParameterField.Value) return EditorNumber.Time(text, label);
        var negative = text.TrimStart().StartsWith('-');
        var value = EditorNumber.Time(negative ? text.TrimStart()[1..] : text, label);
        return negative ? -value : value;
    }
}
