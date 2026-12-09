using System.Globalization;
using System.Windows.Input;
using Simulador.Application.Analysis;
using Simulador.Desktop.Commands;
using Simulador.Model;

namespace Simulador.Desktop.ViewModels;

/// <summary>
/// The «Ajustar a datos» window: reads pasted times, fits every family off the interface thread, shows them
/// ranked by AIC with a histogram, and loads the chosen one, rounded, into the distribution editor that opened it.
/// </summary>
public sealed class DistributionFitViewModel : ObservableObject
{
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");

    private readonly DistributionEditorViewModel _editor;
    private string _data = "", _error = "", _summary = "";
    private bool _busy;
    private IReadOnlyList<FitRow> _rows = [];
    private FitRow? _selected;
    private FitHistogram? _histogram;
    private double? _constant;

    public DistributionFitViewModel(DistributionEditorViewModel editor)
    {
        _editor = editor ?? throw new ArgumentNullException(nameof(editor));
        FitCommand = new AsyncCommand(FitAsync, () => !IsBusy && !string.IsNullOrWhiteSpace(Data), error =>
        {
            Show(null, [], null, "");
            Error = $"No se pudo ajustar: {error.Message}";
        });
    }

    public ICommand FitCommand { get; }

    /// <summary>The pasted times, in seconds.</summary>
    public string Data
    {
        get => _data;
        set
        {
            if (!Set(ref _data, value ?? "")) return;
            Error = "";
            if (_constant is not null || Rows.Count > 0) Show(null, [], null, "");
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public string Error
    {
        get => _error;
        private set
        {
            if (!Set(ref _error, value)) return;
            Raise(nameof(HasError));
            Raise(nameof(ChartHint));
        }
    }

    public bool HasError => _error.Length > 0;

    /// <summary>How many values and their mean, deviation and range, or that they are all equal.</summary>
    public string Summary { get => _summary; private set => Set(ref _summary, value); }

    public bool IsBusy
    {
        get => _busy;
        private set
        {
            if (!Set(ref _busy, value)) return;
            Raise(nameof(CanUse));
            Raise(nameof(ChartHint));
        }
    }

    /// <summary>The continuous families ranked by AIC, then the discrete ones if every value is whole.</summary>
    public IReadOnlyList<FitRow> Rows { get => _rows; private set => Set(ref _rows, value); }

    public FitRow? Selected
    {
        get => _selected;
        set
        {
            if (!Set(ref _selected, value)) return;
            foreach (var name in new[] { nameof(Shape), nameof(ModelLabel), nameof(SelectedNote), nameof(HasSelectedNote), nameof(CanUse), nameof(UseLabel) })
                Raise(name);
        }
    }

    public FitHistogram? Histogram { get => _histogram; private set => Set(ref _histogram, value); }

    /// <summary>The selected family over the bars, or null.</summary>
    public FitShape? Shape => _selected?.Shape;

    public string ModelLabel => _selected?.Family ?? "";

    /// <summary>Why the selected family was rejected, left out or cannot be used.</summary>
    public string SelectedNote => _selected?.Note ?? "";

    public bool HasSelectedNote => SelectedNote.Length > 0;

    /// <summary>What the chart says when there are no bars.</summary>
    public string ChartHint => IsBusy ? "Comparando las familias con tus tiempos…"
        : HasError ? "Corrige los datos indicados y vuelve a pulsar «Ajustar»."
        : _constant is not null ? "Todos los tiempos son iguales. Pulsa «Usar constante» para llevar ese valor al editor."
        : "Pulsa «Ajustar» para ver el histograma y comparar las familias.";

    public bool CanUse => !IsBusy && (_constant is not null || _selected?.CanUse == true);

    public string UseLabel => _constant is not null ? "Usar constante" : _selected is { } row ? $"Usar {row.Family}" : "Usar";

    /// <summary>Reads <see cref="Data"/> and fits it; a text it cannot read clears the results and says why.</summary>
    public async Task FitAsync()
    {
        if (IsBusy) return;
        var measurements = Data;
        FitData data;
        try { data = FitData.Parse(measurements); }
        catch (ArgumentException error)
        {
            Show(null, [], null, "");
            Error = error.Message;
            return;
        }
        Error = "";
        IsBusy = true;
        try
        {
            var (report, histogram, rows) = await Task.Run(() => Compute(data));
            if (Data == measurements) Show(report.Constant, rows, histogram, Describe(data, report.Constant));
        }
        finally { IsBusy = false; }
    }

    /// <summary>Loads the constant or the selected family, rounded, into the editor; false if there is nothing valid.</summary>
    public bool Use()
    {
        if (!CanUse) return false;
        var distribution = _constant is { } value ? new ConstantDistribution(value) : _selected?.Candidate.ForUse;
        if (distribution is null) return false;
        _editor.Load(distribution);
        return true;
    }

    private void Show(double? constant, IReadOnlyList<FitRow> rows, FitHistogram? histogram, string summary)
    {
        _constant = constant;
        Selected = null;
        Rows = rows;
        Histogram = histogram;
        Summary = summary;
        Selected = rows.Count > 0 ? rows[0] : null;
        foreach (var name in new[] { nameof(CanUse), nameof(UseLabel), nameof(ChartHint) }) Raise(name);
    }

    private static (FitReport Report, FitHistogram? Histogram, IReadOnlyList<FitRow> Rows) Compute(FitData data)
    {
        var report = DistributionFit.Fit(data);
        if (report.Constant is not null) return (report, null, []);
        var histogram = FitHistogram.From(data);
        return (report, histogram, Group(report.Continuous, histogram).Concat(Group(report.Discrete, histogram)).ToArray());
    }

    private static IEnumerable<FitRow> Group(IReadOnlyList<FitCandidate> candidates, FitHistogram histogram)
    {
        var estimated = candidates.Where(candidate => candidate.Exact is not null).ToArray();
        var best = estimated.Length > 0 ? estimated.Min(candidate => candidate.Aic) : double.NaN;
        return candidates.Select(candidate =>
            new FitRow(candidate, best, candidate.Exact is null ? null : histogram.Model(candidate))).ToArray();
    }

    private static string Describe(FitData data, double? constant)
    {
        var count = data.Count.ToString("N0", Spanish);
        if (constant is { } value) return $"Los {count} valores son iguales a {Number(value)} s: lo que mejor los describe es una constante.";
        return $"{count} valores · media {Number(data.Mean)} s · desviación {Number(data.StandardDeviation)} s · " +
            $"mínimo {Number(data.Minimum)} s · máximo {Number(data.Maximum)} s";
    }

    private static string Number(double value) =>
        Math.Abs(value) >= 1000 ? value.ToString("N0", Spanish) : value.ToString("G4", Spanish);
}
