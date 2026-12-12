using System.Globalization;
using System.Text;
using Simulador.Application.Execution;
using Simulador.Model;

namespace Simulador.Application.Analysis;

/// <summary>
/// The results as CSV tables for a spreadsheet: the list separator and decimal mark of the culture
/// (<c>;</c> and comma in Spanish), full numbers without thousands separators, the mean and the 95 %
/// half-width in separate columns and percentages in %. What does not exist is left empty; a value out
/// of the range of double is written «fuera de rango».
/// </summary>
public static class ResultsCsv
{
    private const string OutOfRange = "fuera de rango";

    public static string Elements(ExperimentResult experiment, CultureInfo culture)
    {
        var table = new Table(culture, "Elemento", "Clase", "Salidas", "Salidas ±", "Contenido medio", "Contenido medio ±",
            "Utilización (%)", "Utilización (%) ±", "Averías (%)", "Averías (%) ±", "Preparación (%)", "Preparación (%) ±",
            "Fuera de turno (%)", "Fuera de turno (%) ±");
        foreach (var node in experiment.Summary.Nodes.Where(node => node.Kind != FlowNodeKind.Waypoint))
        {
            // Groups and resources serve parts without passing them on: they have no outputs.
            var moves = NodeKinds.PassesParts(node.Kind);
            table.Row([node.Id, KindName(node.Kind), .. moves ? Pair(node.Transferred, false, culture) : ["", ""],
                .. Pair(node.MeanContent, false, culture), .. Pair(node.Utilization, true, culture),
                .. Pair(node.DownFraction, true, culture), .. Pair(node.SetupFraction, true, culture), .. Pair(node.OffShiftFraction, true, culture)]);
        }
        return table.ToString();
    }

    public static string Types(ExperimentResult experiment, IReadOnlyList<EntityTypeDefinition> catalog, CultureInfo culture)
    {
        var table = new Table(culture, "Tipo", "Nombre", "Creadas", "Creadas ±", "Terminadas", "Terminadas ±", "Consumidas", "Consumidas ±",
            "En el sistema", "En el sistema ±", "Permanencia media (s)", "Permanencia media (s) ±", "Espera media (s)", "Espera media (s) ±");
        foreach (var type in experiment.Summary.Types)
            table.Row([type.Type.ToString(culture), catalog.FirstOrDefault(entry => entry.Type == type.Type)?.Name ?? "",
                .. Pair(type.Created, false, culture), .. Pair(type.Completed, false, culture), .. Pair(type.Consumed, false, culture),
                .. Pair(type.InSystem, false, culture), .. Pair(type.MeanTimeInSystem, false, culture), .. Pair(type.MeanWaitingTime, false, culture)]);
        return table.ToString();
    }

    /// <summary>One row per replication; the project measures and the milestones' mean durations follow the plant columns.</summary>
    public static string Replications(ExperimentResult experiment, CultureInfo culture)
    {
        var first = experiment.Replications.Count > 0 ? experiment.Replications[0].Window : null;
        var table = new Table(culture, ["Réplica", "Semilla", "Salidas", "Salidas por hora", "En el sistema (medio)",
            "Espera media (s)", "Permanencia media (s)", .. first?.Measures.Select(measure => measure.Name) ?? [],
            .. first?.Milestones.Select(milestone => $"Hito · {milestone.Name} (s)") ?? []]);
        foreach (var replication in experiment.Replications)
        {
            var window = replication.Window;
            table.Row([replication.Number.ToString(culture), replication.Seed.ToString(culture), window.Completed.ToString(culture),
                Number(window.ThroughputPerHour, culture), Number(window.MeanWorkInProcess, culture),
                Number(window.MeanWaitingTime, culture), Number(window.MeanTimeInSystem, culture),
                .. window.Measures.Select(measure => Number(measure.Value, culture)),
                .. window.Milestones.Select(milestone => Number(milestone.MeanDuration, culture))]);
        }
        return table.ToString();
    }

    /// <summary>The project measures and then the milestones (mean duration and how many were reached per replication).</summary>
    public static string Measures(ExperimentResult experiment, CultureInfo culture)
    {
        var table = new Table(culture, "Nombre", "Clase", "Objetivo", "Media", "Media ±", "Cumplidos", "Cumplidos ±");
        foreach (var measure in experiment.Summary.Measures)
            table.Row([measure.Name, "Medida", GoalName(measure.Goal), .. Pair(measure.Value, false, culture), "", ""]);
        foreach (var milestone in experiment.Summary.Milestones)
            table.Row([milestone.Name, "Hito (s)", GoalName(MeasureGoal.Minimize), .. Pair(milestone.MeanDuration, false, culture),
                .. Pair(milestone.Count, false, culture)]);
        return table.ToString();
    }

    public static string GoalName(MeasureGoal goal) => goal switch
    {
        MeasureGoal.Maximize => "maximizar",
        MeasureGoal.Minimize => "minimizar",
        _ => ""
    };

    /// <summary>One row per interval; «Calentamiento» says whether it lies in the warm-up («sí», «en parte», «no»).</summary>
    public static string Series(RunSeries series, double warmUp, CultureInfo culture)
    {
        var percent = series.Measures.Select(measure => measure.Kind == SeriesKind.Utilization).ToArray();
        var table = new Table(culture, ["Desde (s)", "Hasta (s)", "Calentamiento",
            .. series.Measures.Select((measure, m) => percent[m] ? measure.Label + " (%)" : measure.Label)]);
        for (var i = 0; i < series.Count; i++)
        {
            var (start, end) = (series.Start(i), series.End(i));
            var warm = end <= warmUp ? "sí" : start < warmUp ? "en parte" : "no";
            table.Row([Number(start, culture), Number(end, culture), warm,
                .. series.Values.Select((values, m) => Number(percent[m] ? values[i] * 100 : values[i], culture))]);
        }
        return table.ToString();
    }

    /// <summary>One row per scenario and measure, with its difference to the scenario <paramref name="baseline"/>.</summary>
    public static string Scenarios(IReadOnlyList<Scenario> scenarios, int baseline, CultureInfo culture)
    {
        var table = new Table(culture, "Escenario", "Réplicas", "Medida", "Media", "Media ±", "Diferencia con la base", "Diferencia ±", "Diferencia clara");
        var measures = ScenarioComparison.Measures(scenarios);
        var reference = scenarios.Count > 0 ? scenarios[Math.Clamp(baseline, 0, scenarios.Count - 1)] : null;
        foreach (var scenario in scenarios)
            foreach (var measure in measures)
            {
                var label = measure.Label + (measure.IsPercent ? " (%)" : measure.Unit == " s" ? " (s)" : "");
                string[] difference = ["", "", ""];
                if (!ReferenceEquals(scenario, reference)
                    && ScenarioComparison.Compare(scenario.Experiment, reference!.Experiment, measure) is { } found)
                {
                    var scale = measure.IsPercent ? 100 : 1;
                    difference = [Number(found.Mean * scale, culture), Number(found.HalfWidth * scale, culture), found.HasSeedOverlap ? "Sin IC por semillas compartidas" : found.IsClear ? "sí" : "no"];
                }
                table.Row([scenario.Name, scenario.Experiment.Replications.Count.ToString(culture), label,
                    .. Pair(ScenarioComparison.EstimateOf(scenario.Experiment, measure), measure.IsPercent, culture), .. difference]);
            }
        return table.ToString();
    }

    /// <summary>
    /// Writes <c>&lt;name&gt;-elementos.csv</c>, <c>-tipos</c>, <c>-replicas</c>, <c>-medidas</c> (when there are
    /// measures or milestones), <c>-series</c> (when the run was measured in intervals) and <c>-escenarios</c>
    /// (when there are scenarios) next to <paramref name="path"/>,
    /// in UTF-8 with BOM; returns the files written.
    /// </summary>
    public static IReadOnlyList<string> Write(string path, ExperimentResult experiment, IReadOnlyList<EntityTypeDefinition> catalog,
        IReadOnlyList<Scenario> scenarios, int baseline, CultureInfo culture)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
        var name = Path.GetFileNameWithoutExtension(path);
        var tables = new List<(string Suffix, string Content)>
        {
            ("elementos", Elements(experiment, culture)),
            ("tipos", Types(experiment, catalog, culture)),
            ("replicas", Replications(experiment, culture))
        };
        if (experiment.Summary.Measures.Count > 0 || experiment.Summary.Milestones.Count > 0)
            tables.Add(("medidas", Measures(experiment, culture)));
        if (experiment.Series is { } series) tables.Add(("series", Series(series, experiment.WarmUp, culture)));
        if (scenarios.Count > 0) tables.Add(("escenarios", Scenarios(scenarios, baseline, culture)));
        var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        var written = new List<string>();
        foreach (var (suffix, content) in tables)
        {
            var file = Path.Combine(folder, $"{name}-{suffix}.csv");
            File.WriteAllText(file, content, encoding);
            written.Add(file);
        }
        return written;
    }

    internal static string KindName(FlowNodeKind kind) => NodeKinds.Name(kind);

    /// <summary>Mean and half-width; both empty when the measure never existed.</summary>
    private static string[] Pair(Estimate estimate, bool percent, CultureInfo culture)
    {
        if (estimate.Samples == 0) return ["", ""];
        var scale = percent ? 100 : 1;
        return [Number(estimate.Mean * scale, culture), Number(estimate.HalfWidth * scale, culture)];
    }

    /// <summary>15 significant digits (enough to drop binary noise such as 40,000000000000007), no thousands separator.</summary>
    internal static string Number(double value, CultureInfo culture) =>
        double.IsNaN(value) ? "" : double.IsInfinity(value) ? OutOfRange : (value == 0 ? 0 : value).ToString("G15", culture);

    private sealed class Table
    {
        private readonly StringBuilder _text = new();
        private readonly string _separator;

        public Table(CultureInfo culture, params string[] header)
        {
            var separator = culture.TextInfo.ListSeparator;
            // A culture whose list separator is its decimal mark would make numbers ambiguous.
            _separator = string.IsNullOrEmpty(separator) || separator == culture.NumberFormat.NumberDecimalSeparator ? ";" : separator;
            Row(header);
        }

        public void Row(IEnumerable<string> fields) =>
            _text.Append(string.Join(_separator, fields.Select(Quote))).Append("\r\n");

        private string Quote(string field) =>
            field.Contains(_separator, StringComparison.Ordinal) || field.IndexOfAny(['"', '\r', '\n']) >= 0
                ? $"\"{field.Replace("\"", "\"\"", StringComparison.Ordinal)}\""
                : field;

        public override string ToString() => _text.ToString();
    }
}
