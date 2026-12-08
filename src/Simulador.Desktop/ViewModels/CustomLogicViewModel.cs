using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Windows.Input;
using Simulador.Desktop.Commands;
using Simulador.Model;
using Simulador.Model.Expressions;

namespace Simulador.Desktop.ViewModels;

public sealed class LabelEditorRow(string name, string initialValue, Action<LabelEditorRow> remove) : ObservableObject
{
    private string _name = name, _initialValue = initialValue;
    private ICommand? _removeCommand;

    public string Name { get => _name; set => Set(ref _name, value); }
    public string InitialValue { get => _initialValue; set => Set(ref _initialValue, value); }
    public ICommand RemoveCommand => _removeCommand ??= new RelayCommand(() => remove(this));
}

public sealed partial class CustomLogicViewModel : ObservableObject
{
    private readonly Action _changed;
    private FlowNodeDefinition? _node;
    private string _enter = "", _beforeExit = "";

    internal CustomLogicViewModel(Action changed)
    {
        _changed = changed;
        AddLabelCommand = new RelayCommand(() =>
        {
            var index = 1;
            while (Labels.Any(row => row.Name == $"etiqueta_{index}")) index++;
            Add(new ElementLabel($"etiqueta_{index}", 0));
            _changed();
        });
    }

    public bool HasElement => _node is not null;
    public bool SupportsEnter => _node is not null && TriggerDefinition.SupportsEnter(_node);
    public bool SupportsBeforeExit => _node is not null && TriggerDefinition.SupportsBeforeExit(_node);
    public ObservableCollection<LabelEditorRow> Labels { get; } = [];
    public ICommand AddLabelCommand { get; }
    public string Enter
    {
        get => _enter;
        set { if (Set(ref _enter, value)) { Raise(nameof(EnterError)); _changed(); } }
    }
    public string BeforeExit
    {
        get => _beforeExit;
        set { if (Set(ref _beforeExit, value)) { Raise(nameof(BeforeExitError)); _changed(); } }
    }
    public string EnterError => CheckActions(Enter);
    public string BeforeExitError => CheckActions(BeforeExit);

    internal void Load(FlowNodeDefinition? node)
    {
        _node = node;
        Labels.Clear();
        if (node is not null)
            foreach (var label in node.Labels) Add(label);
        Enter = node?.Triggers is { } enter ? string.Join(Environment.NewLine, enter.Enter.Select(action => action.Text)) : "";
        BeforeExit = node?.Triggers is { } exit ? string.Join(Environment.NewLine, exit.BeforeExit.Select(action => action.Text)) : "";
        LoadLifecycle(node);
        Raise(nameof(HasElement)); Raise(nameof(SupportsEnter)); Raise(nameof(SupportsBeforeExit));
    }

    internal FlowNodeDefinition Build(FlowNodeDefinition node)
    {
        var enter = SupportsEnter ? ReadActions(Enter) : [];
        var exit = SupportsBeforeExit ? ReadActions(BeforeExit) : [];
        var triggers = WithLifecycle(new TriggerDefinition(enter, exit));
        var result = node with
        {
            Labels = Labels.Select(BuildLabel).ToImmutableArray(),
            Triggers = enter.IsEmpty && exit.IsEmpty && !triggers.HasLifecycle ? null : triggers
        };
        ExpressionValidation.ValidateLabels(result);
        return result;
    }

    private void Add(ElementLabel label)
    {
        var row = new LabelEditorRow(label.Name, label.InitialValue.ToString("R", CultureInfo.InvariantCulture),
            item => { if (Labels.Remove(item)) _changed(); });
        row.PropertyChanged += (_, _) => _changed();
        Labels.Add(row);
    }

    private static ElementLabel BuildLabel(LabelEditorRow row)
    {
        if (!double.TryParse(row.InitialValue.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ||
            !double.IsFinite(value))
            throw new ArgumentException($"Etiqueta «{row.Name}»: escribe un valor finito con coma o punto decimal.");
        return new ElementLabel(row.Name.Trim(), value);
    }

    private static string CheckActions(string text)
    {
        try { _ = ReadActions(text); }
        catch (ArgumentException error) { return error.Message; }
        return "";
    }

    private static ImmutableArray<ExpressionActionDefinition> ReadActions(string text)
    {
        using var reader = new StringReader(text);
        var actions = ImmutableArray.CreateBuilder<ExpressionActionDefinition>();
        var lineNumber = 0;
        while (reader.ReadLine() is { } line)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line)) continue;
            if (actions.Count == TriggerDefinition.MaxActions)
                throw new ArgumentException($"Línea {lineNumber}: deja como máximo {TriggerDefinition.MaxActions} acciones.");
            var action = new ExpressionActionDefinition(line);
            try { _ = action.Parse(); }
            catch (ExpressionException error) { throw new ArgumentException($"Línea {lineNumber}. {error.Message}", error); }
            actions.Add(action);
        }
        return actions.ToImmutable();
    }
}
