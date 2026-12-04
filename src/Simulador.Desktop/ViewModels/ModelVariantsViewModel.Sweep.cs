using System.Windows.Input;
using Simulador.Application;
using Simulador.Application.Editing;

namespace Simulador.Desktop.ViewModels;

internal sealed partial class ModelVariantsViewModel
{
    private string? _sweepParameter;
    private string _sweepError = "", _sweepFrom = "", _sweepTo = "", _sweepStep = "";

    public IReadOnlyList<string> SweepParameters { get; private set; } = [];
    public ICommand GenerateCommand { get; }
    public string SweepError { get => _sweepError; private set => Set(ref _sweepError, value); }
    public string SweepFrom { get => _sweepFrom; set => Set(ref _sweepFrom, value); }
    public string SweepTo { get => _sweepTo; set => Set(ref _sweepTo, value); }
    public string SweepStep { get => _sweepStep; set => Set(ref _sweepStep, value); }

    public string? SweepParameter
    {
        get => _sweepParameter;
        set { if (Set(ref _sweepParameter, value)) CommandManager.InvalidateRequerySuggested(); }
    }

    private void RefreshSweep(SimulationProject project, bool reset)
    {
        if (reset) { SweepFrom = SweepTo = SweepStep = SweepError = ""; }
        var names = project.Parameters.Select(parameter => parameter.Name).ToArray();
        if (!reset && SweepParameters.SequenceEqual(names)) return;
        var selected = reset ? null : SweepParameter;
        SweepParameters = Array.AsReadOnly(names);
        Raise(nameof(SweepParameters));
        SweepParameter = names.FirstOrDefault(name => name == selected) ?? names.FirstOrDefault();
    }

    private void GenerateSweep()
    {
        if (SweepParameter is not { } parameter) return;
        IReadOnlyList<string> names = [];
        if (!_owner.EditProjectFromPanel(editor => names = editor.GenerateSweep(parameter,
            EditorNumber.Time(SweepFrom, "Desde"), EditorNumber.Time(SweepTo, "Hasta"),
            EditorNumber.Time(SweepStep, "Paso")), "Barrido generado.", out var error))
        {
            SweepError = error ?? "";
            return;
        }
        SweepError = "";
        Load(Items.Single(variant => variant.Name == names[0]));
        _owner.Inform($"{names.Count} variantes creadas.");
    }
}
