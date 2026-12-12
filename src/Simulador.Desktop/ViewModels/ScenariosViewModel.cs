using System.Windows.Input;
using Simulador.Application;
using Simulador.Application.Analysis;
using Simulador.Application.Execution;
using Simulador.Desktop.Commands;
using Simulador.Desktop.Controls;
using Simulador.Model;

namespace Simulador.Desktop.ViewModels;

/// <summary>
/// Results of finished experiments kept under a name (up to <see cref="Limit"/>, in memory, cleared with
/// the project) and compared with the base: each figure carries its difference as «Δ ± IC 95 %», paired
/// when the seeds and replications match and Welch for disjoint seeds.
/// </summary>
internal sealed class ScenariosViewModel : ObservableObject
{
    public const int Limit = 30;
    private readonly List<Scenario> _scenarios = [];
    private string _newName = "Escenario 1";
    private int _baseIndex;
    private ScenarioMeasure? _element;
    private ScenarioMeasure _chartMeasure = ScenarioMeasure.Plant[0];

    public IReadOnlyList<Scenario> List => _scenarios;
    public bool HasScenarios => _scenarios.Count > 0;
    public IReadOnlyList<ScenarioRow> Rows { get; private set; } = [];
    public IReadOnlyList<string> BaseOptions => _scenarios.Select(scenario => scenario.Name).ToArray();
    public IReadOnlyList<ScenarioMeasure> ElementOptions { get; private set; } = [];
    public IReadOnlyList<ScenarioMeasure> ChartOptions { get; private set; } = ScenarioMeasure.Plant;
    public IReadOnlyList<ScenarioPoint> ChartPoints { get; private set; } = [];
    public string BestText { get; private set; } = "";

    public ScenarioMeasure ChartMeasure
    {
        get => _chartMeasure;
        set { if (value is not null && Set(ref _chartMeasure, value)) RefreshChart(); }
    }

    /// <summary>Name of the next scenario; empty takes «Escenario N».</summary>
    public string NewName { get => _newName; set => Set(ref _newName, value ?? ""); }

    public int BaseIndex
    {
        get => _baseIndex;
        set { if (value >= 0 && value < _scenarios.Count && Set(ref _baseIndex, value)) Refresh(); }
    }

    /// <summary>The measure of the last column: a project measure, a milestone, or an element's utilization or mean content.</summary>
    public ScenarioMeasure? ElementMeasure
    {
        get => _element;
        set { if (value is not null && Set(ref _element, value)) Refresh(); }
    }

    public string ElementHeader => _element?.Label ?? "Elemento";

    public string Summary
    {
        get
        {
            if (_scenarios.Count == 0)
                return "Termina una corrida y guárdala como escenario; cambia el modelo, vuelve a ejecutar y guarda otro para compararlos.";
            var reference = _scenarios[_baseIndex];
            var others = _scenarios.Where(scenario => !ReferenceEquals(scenario, reference)).ToArray();
            var paired = others.Count(scenario => ScenarioComparison.ArePaired(scenario.Experiment, reference.Experiment));
            var method = others.Length == 0 ? "guarda otro para ver diferencias"
                : others.Any(s => ScenarioComparison.HasUnpairedOverlap(s.Experiment, reference.Experiment))
                    ? "Para obtener el IC de cada diferencia, usa las mismas semillas en el mismo orden o conjuntos sin semillas comunes"
                : paired == others.Length ? "diferencias pareadas: mismas semillas y réplicas"
                : paired == 0 ? "diferencias de Welch: semillas o réplicas distintas"
                : "diferencias pareadas donde coinciden semillas y réplicas, de Welch en los demás";
            return $"{_scenarios.Count} de {Limit} escenarios · base «{reference.Name}» · {method} · IC 95 %. Una diferencia es clara cuando su intervalo no contiene el 0.";
        }
    }

    /// <summary>Keeps <paramref name="experiment"/> under <see cref="NewName"/>; returns why it could not, or null.</summary>
    public string? Save(ExperimentResult experiment)
    {
        if (_scenarios.Count >= Limit) return $"Hay {Limit} escenarios, el máximo: quita uno para guardar otro.";
        var name = string.IsNullOrWhiteSpace(NewName) ? DefaultName() : NewName.Trim();
        if (_scenarios.FirstOrDefault(scenario => ReferenceEquals(scenario.Experiment, experiment)) is { } same)
            return $"Este resultado ya está guardado como «{same.Name}». Cambia el modelo y vuelve a ejecutar para tener otro.";
        if (_scenarios.Any(scenario => string.Equals(scenario.Name, name, StringComparison.CurrentCultureIgnoreCase)))
            return $"Ya hay un escenario «{name}»: elige otro nombre.";
        _scenarios.Add(new Scenario(name, experiment));
        NewName = DefaultName();
        Refresh();
        return null;
    }

    internal string? RecordVariant(string name, ExperimentResult experiment)
    {
        var index = _scenarios.FindIndex(item => string.Equals(item.ModelVariantName, name, StringComparison.OrdinalIgnoreCase));
        if (index >= 0) _scenarios[index] = _scenarios[index] with { Experiment = experiment };
        else
        {
            if (_scenarios.Count >= Limit) return "La comparación está llena. Quita un resultado para guardar otro.";
            var displayName = name;
            var suffix = 1;
            while (_scenarios.Any(item => string.Equals(item.Name, displayName, StringComparison.CurrentCultureIgnoreCase)))
                displayName = suffix++ == 1 ? $"{name} · variante" : $"{name} · variante {suffix - 1}";
            index = _scenarios.Count;
            _scenarios.Add(new Scenario(displayName, experiment) { ModelVariantName = name });
            if (name == ModelScenario.BaseName) _baseIndex = index;
        }
        NewName = DefaultName();
        Refresh();
        return null;
    }

    internal int NewRowsFor(IEnumerable<string> variantNames)
    {
        var registered = _scenarios.Select(item => item.ModelVariantName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return variantNames.Distinct(StringComparer.OrdinalIgnoreCase).Count(name => !registered.Contains(name));
    }

    internal void RenameVariant(string oldName, string newName)
    {
        var index = _scenarios.FindIndex(item => string.Equals(item.ModelVariantName, oldName, StringComparison.OrdinalIgnoreCase));
        if (index < 0) return;
        var row = _scenarios[index];
        var displayName = string.Equals(row.Name, oldName, StringComparison.OrdinalIgnoreCase) &&
            !_scenarios.Any(item => !ReferenceEquals(item, row) && string.Equals(item.Name, newName, StringComparison.CurrentCultureIgnoreCase))
            ? newName : row.Name;
        _scenarios[index] = row with { Name = displayName, ModelVariantName = newName };
        NewName = DefaultName();
        Refresh();
    }

    internal void DetachVariant(string name)
    {
        var index = _scenarios.FindIndex(item => string.Equals(item.ModelVariantName, name, StringComparison.OrdinalIgnoreCase));
        if (index < 0) return;
        _scenarios[index] = _scenarios[index] with { ModelVariantName = null };
        Refresh();
    }

    public void Remove(Scenario scenario)
    {
        var index = _scenarios.IndexOf(scenario);
        if (index < 0) return;
        _scenarios.RemoveAt(index);
        // Removing the base makes the first scenario the base.
        if (index == _baseIndex) _baseIndex = 0;
        else if (index < _baseIndex) _baseIndex--;
        NewName = DefaultName();
        Refresh();
    }

    public void Clear()
    {
        _scenarios.Clear();
        _baseIndex = 0;
        NewName = DefaultName();
        Refresh();
    }

    private string DefaultName()
    {
        var number = _scenarios.Count + 1;
        while (_scenarios.Any(scenario => scenario.Name == $"Escenario {number}")) number++;
        return $"Escenario {number}";
    }

    private void Refresh()
    {
        ElementOptions = [.. ScenarioComparison.ProjectMeasures(_scenarios), .. ScenarioComparison.ElementMeasures(_scenarios)];
        ChartOptions = [.. ScenarioMeasure.Plant, .. ElementOptions];
        if (!ChartOptions.Contains(_chartMeasure)) _chartMeasure = ChartOptions[0];
        if (_element is null || !ElementOptions.Contains(_element))
            _element = ElementOptions.FirstOrDefault(measure => measure.Kind == ScenarioMeasureKind.Utilization) ?? ElementOptions.FirstOrDefault();
        var reference = _scenarios.Count > 0 ? _scenarios[_baseIndex] : null;
        Rows = _scenarios.Select(scenario => Row(scenario, reference!)).ToArray();
        foreach (var name in new[] { nameof(Rows), nameof(HasScenarios), nameof(BaseOptions), nameof(BaseIndex), nameof(ElementOptions),
                     nameof(ElementMeasure), nameof(ElementHeader), nameof(Summary), nameof(ChartOptions), nameof(ChartMeasure) })
            Raise(name);
        RefreshChart();
    }

    private void RefreshChart()
    {
        ChartPoints = _scenarios.Select((scenario, index) =>
        {
            var estimate = ScenarioComparison.EstimateOf(scenario.Experiment, ChartMeasure);
            return new ScenarioPoint(scenario.Name, estimate.Samples == 0 ? double.NaN : estimate.Mean,
                estimate.HalfWidth, index == _baseIndex);
        }).ToArray();
        BestText = DescribeBest();
        Raise(nameof(ChartPoints));
        Raise(nameof(BestText));
    }

    private string DescribeBest()
    {
        if (ScenarioComparison.Best(_scenarios, ChartMeasure) is not { } best) return "";
        var baseline = _scenarios[_baseIndex];
        var title = $"Mejor en {ChartMeasure.Label}: «{best.Name}»";
        if (ReferenceEquals(best, baseline)) return title + ", la base.";
        if (ScenarioComparison.Compare(best.Experiment, baseline.Experiment, ChartMeasure) is not { } delta)
            return title + ". La base no tiene datos comparables.";
        var text = ResultsViewModel.Format(new Estimate(delta.Mean, double.NaN, 1), ChartMeasure.IsPercent, ChartMeasure.Unit);
        var sign = delta.Mean > 0 ? "+" : "";
        var clarity = delta.HasSeedOverlap ? "sin IC por semillas compartidas" : delta.IsClear ? "clara" : "no clara";
        return $"{title}, {sign}{text} frente a la base ({clarity}).";
    }

    private ScenarioRow Row(Scenario scenario, Scenario reference)
    {
        var isBase = ReferenceEquals(scenario, reference);
        var measures = _element is null ? ScenarioMeasure.Plant : [.. ScenarioMeasure.Plant, _element];
        var cells = measures.Select(measure => Cell(scenario, reference, measure, isBase)).ToArray();
        var clear = isBase ? "Base"
            : ScenarioComparison.HasUnpairedOverlap(scenario.Experiment, reference.Experiment) ? "Sin IC por semillas compartidas"
            : scenario.Experiment.Replications.Count < 2 || reference.Experiment.Replications.Count < 2 ? "Sin intervalo: hacen falta 2 réplicas o más"
            : string.Join(", ", measures.Zip(cells).Where(pair => pair.Second.IsClear).Select(pair => pair.First.Label + (pair.Second.Up ? " ↑" : " ↓"))) is { Length: > 0 } list
                ? list : "Ninguna";
        return new ScenarioRow(scenario, scenario.Experiment.Replications.Count.ToString("N0"), isBase, cells[0], cells[1], cells[2], cells[3],
            _element is null ? new ScenarioCell("—", "", false, false) : cells[4], clear, new RelayCommand(() => Remove(scenario)));
    }

    private static ScenarioCell Cell(Scenario scenario, Scenario reference, ScenarioMeasure measure, bool isBase)
    {
        var value = ResultsViewModel.Format(ScenarioComparison.EstimateOf(scenario.Experiment, measure), measure.IsPercent, measure.Unit);
        if (isBase) return new ScenarioCell(value, "", false, false);
        if (ScenarioComparison.Compare(scenario.Experiment, reference.Experiment, measure) is not { } difference)
            return new ScenarioCell(value, "Δ —", false, false);
        var text = ResultsViewModel.Format(new Estimate(difference.Mean, difference.HalfWidth, 2), measure.IsPercent, measure.Unit);
        return new ScenarioCell(value, "Δ " + (difference.Mean > 0 ? "+" : "") + text, difference.IsClear, difference.Mean > 0);
    }
}

/// <summary>A figure of a scenario and, below it, its difference with the base.</summary>
internal sealed record ScenarioCell(string Value, string Delta, bool IsClear, bool Up);

internal sealed record ScenarioRow(Scenario Scenario, string Replications, bool IsBase, ScenarioCell Outputs, ScenarioCell WorkInProcess,
    ScenarioCell Waiting, ScenarioCell Residence, ScenarioCell Element, string Clear, ICommand RemoveCommand)
{
    public string Name => Scenario.Name;
}
