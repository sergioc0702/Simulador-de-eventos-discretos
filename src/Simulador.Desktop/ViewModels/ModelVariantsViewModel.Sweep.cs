using System.Collections.ObjectModel;
using System.Windows.Input;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Desktop.Commands;

namespace Simulador.Desktop.ViewModels;

/// <summary>
/// The sweep: the first parameter in <see cref="SweepParameter"/> and its range, and up to two more in
/// <see cref="ExtraAxes"/>. «Generar variantes» makes every combination; «Optimizar» searches the same grid.
/// </summary>
internal sealed partial class ModelVariantsViewModel
{
    private string? _sweepParameter;
    private string _sweepError = "", _sweepFrom = "", _sweepTo = "", _sweepStep = "";

    public IReadOnlyList<string> SweepParameters { get; private set; } = [];
    public ICommand GenerateCommand { get; }
    public ICommand AddAxisCommand { get; }
    public string SweepError { get => _sweepError; private set => Set(ref _sweepError, value); }
    public string SweepFrom { get => _sweepFrom; set => Set(ref _sweepFrom, value); }
    public string SweepTo { get => _sweepTo; set => Set(ref _sweepTo, value); }
    public string SweepStep { get => _sweepStep; set => Set(ref _sweepStep, value); }
    /// <summary>The second and third parameter of a combined sweep.</summary>
    public ObservableCollection<SweepAxisRow> ExtraAxes { get; } = [];

    public string? SweepParameter
    {
        get => _sweepParameter;
        set { if (Set(ref _sweepParameter, value)) CommandManager.InvalidateRequerySuggested(); }
    }

    private bool CanAddAxis => ExtraAxes.Count + 1 < SweepRange.MaxParameters && SweepParameters.Count > ExtraAxes.Count + 1;

    private void RefreshSweep(SimulationProject project, bool reset)
    {
        if (reset)
        {
            SweepFrom = SweepTo = SweepStep = SweepError = "";
            ExtraAxes.Clear();
        }
        var names = project.Parameters.Select(parameter => parameter.Name).ToArray();
        if (!reset && SweepParameters.SequenceEqual(names)) return;
        var selected = reset ? null : SweepParameter;
        SweepParameters = Array.AsReadOnly(names);
        Raise(nameof(SweepParameters));
        SweepParameter = names.FirstOrDefault(name => name == selected) ?? names.FirstOrDefault();
        // An axis whose parameter is gone goes with it.
        foreach (var axis in ExtraAxes.Where(axis => axis.Parameter is null || !names.Contains(axis.Parameter)).ToArray()) ExtraAxes.Remove(axis);
        foreach (var axis in ExtraAxes) axis.Options = SweepParameters;
    }

    private void AddAxis()
    {
        var taken = ExtraAxes.Select(axis => axis.Parameter).Prepend(SweepParameter).ToHashSet();
        var axis = new SweepAxisRow(SweepParameters, SweepParameters.FirstOrDefault(name => !taken.Contains(name)));
        axis.RemoveCommand = new RelayCommand(() => ExtraAxes.Remove(axis));
        ExtraAxes.Add(axis);
    }

    /// <summary>The ranges as typed; a field that is not a number throws with the name of the field.</summary>
    private IReadOnlyList<SweepRange> ReadRanges(bool useGrid = true)
    {
        if (SweepParameter is not { } parameter) return [];
        var ranges = new List<SweepRange> { Range(parameter, SweepFrom, SweepTo, SweepStep, "", useGrid) };
        foreach (var (axis, index) in ExtraAxes.Select((axis, index) => (axis, index)))
        {
            var suffix = $" del parámetro {index + 2}";
            if (axis.Parameter is not { } name) throw new ArgumentException($"Elige el parámetro {index + 2} del barrido o quítalo.");
            ranges.Add(Range(name, axis.From, axis.To, axis.Step, suffix, useGrid));
        }
        return ranges;
    }

    private static SweepRange Range(string parameter, string from, string to, string step, string suffix, bool useGrid) =>
        useGrid
            ? new(parameter, EditorNumber.Time(from, "Desde" + suffix), EditorNumber.Time(to, "Hasta" + suffix), EditorNumber.Time(step, "Paso" + suffix))
            : new(parameter, EditorNumber.Real(from, "Desde" + suffix), EditorNumber.Real(to, "Hasta" + suffix), 0);

    private void GenerateSweep()
    {
        if (SweepParameter is null) return;
        IReadOnlyList<string> names = [];
        if (!_owner.EditProjectFromPanel(editor => names = editor.GenerateSweep(ReadRanges()), "Barrido generado.", out var error))
        {
            SweepError = error ?? "";
            return;
        }
        SweepError = "";
        Load(Items.Single(variant => variant.Name == names[0]));
        _owner.Inform($"{names.Count} variantes creadas.");
    }
}

/// <summary>A second or third parameter of the sweep and its range.</summary>
internal sealed class SweepAxisRow(IReadOnlyList<string> options, string? parameter) : ObservableObject
{
    private IReadOnlyList<string> _options = options;
    private string? _parameter = parameter;
    private string _from = "", _to = "", _step = "";

    public IReadOnlyList<string> Options { get => _options; set => Set(ref _options, value); }
    public string? Parameter { get => _parameter; set => Set(ref _parameter, value); }
    public string From { get => _from; set => Set(ref _from, value ?? ""); }
    public string To { get => _to; set => Set(ref _to, value ?? ""); }
    public string Step { get => _step; set => Set(ref _step, value ?? ""); }
    public ICommand RemoveCommand { get; set; } = new RelayCommand(() => { });
}
