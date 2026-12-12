using System.Globalization;
using System.Net;
using System.Text;
using Simulador.Application.Execution;
using Simulador.Engine;
using Simulador.Engine.Recording;

namespace Simulador.Application.Analysis;

public sealed record ReportComparison(IReadOnlyList<Scenario> Scenarios, int BaseIndex,
    ScenarioMeasure Measure, ScenarioMeasure? ElementMeasure);

public static partial class ResultsReport
{
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");

    public static string Build(SimulationProject project, NetworkSnapshot snapshot, ExperimentResult experiment,
        DateTimeOffset generatedAt, CultureInfo culture, ReportComparison? comparison = null, RunRecording? recording = null)
    {
        var html = new StringBuilder();
        html.AppendLine("<!doctype html>").AppendLine("<html lang=\"es\"><head><meta charset=\"utf-8\">")
            .AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">")
            .Append("<title>Informe de simulación · ").Append(Escape(project.Name)).AppendLine("</title>")
            .AppendLine(Styles).AppendLine("</head><body><main>")
            .AppendLine("<header><p>Informe de simulación</p>")
            .Append("<h1>").Append(Escape(project.Name)).AppendLine("</h1>")
            .Append("<p><time datetime=\"").Append(generatedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
            .Append("\">").Append(Escape(generatedAt.ToString("D", Spanish))).AppendLine("</time></p></header>");

        html.AppendLine("<section><h2>Ajustes de la corrida</h2><dl class=\"settings\">");
        Definition(html, "Horizonte", ResultPresentation.Number(experiment.Horizon, culture) + " s");
        Definition(html, "Calentamiento", ResultPresentation.Number(experiment.WarmUp, culture) + " s");
        Definition(html, "Réplicas", $"{experiment.Replications.Count.ToString("N0", culture)} de {experiment.RequestedReplications.ToString("N0", culture)}");
        Definition(html, "Semilla inicial", project.Run.Seed.ToString(culture));
        html.AppendLine("</dl></section>");

        var indicators = ResultPresentation.Indicators(snapshot, experiment, culture);
        html.AppendLine("<section><h2>Indicadores</h2><p class=\"note\">Media e IC 95 % cuando hay réplicas suficientes.</p><dl class=\"metrics\">");
        Definition(html, experiment.IsReplicated ? "Salidas por réplica" : "Salidas", indicators.Outputs);
        Definition(html, experiment.IsReplicated ? "En el sistema (medio)" : "En el sistema", indicators.WorkInProcess);
        Definition(html, "Espera media completadas", indicators.Waiting);
        Definition(html, "Permanencia media", indicators.Residence);
        html.AppendLine("</dl></section>");

        WriteMeasures(html, experiment.Summary, culture);
        WriteElements(html, ResultPresentation.Elements(snapshot, experiment, culture), culture);
        WriteMachineStates(html, MachineStates.From(experiment, recording, project.Network), culture);
        WriteSeries(html, experiment.Series, experiment.WarmUp, culture);
        if (recording is not null) WriteCourseCharts(html, project, snapshot, experiment, recording, culture);
        if (comparison is { Scenarios.Count: > 0 }) WriteScenarios(html, comparison, culture);
        return html.AppendLine("</main></body></html>").ToString();
    }

    private static void WriteMeasures(StringBuilder html, ExperimentSummary summary, CultureInfo culture)
    {
        if (summary.Measures.Count == 0 && summary.Milestones.Count == 0) return;
        html.AppendLine("<section><h2>Medidas e hitos</h2><p class=\"note\">Calculadas en cada réplica sobre el período medido.</p>");
        BeginTable(html, ["Nombre", "Objetivo", "Valor", "Cumplidos por réplica"]);
        foreach (var measure in summary.Measures)
        {
            RowHeader(html, measure.Name);
            Cell(html, ResultsCsv.GoalName(measure.Goal));
            Cell(html, ResultPresentation.Format(measure.Value, false, "", culture));
            Cell(html, "");
            html.AppendLine("</tr>");
        }
        foreach (var milestone in summary.Milestones)
        {
            RowHeader(html, $"Hito · {milestone.Name}");
            Cell(html, ResultsCsv.GoalName(MeasureGoal.Minimize));
            Cell(html, ResultPresentation.Format(milestone.MeanDuration, false, " s", culture));
            Cell(html, ResultPresentation.Format(milestone.Count, false, "", culture));
            html.AppendLine("</tr>");
        }
        html.AppendLine("</tbody></table></section>");
    }

    private static void WriteElements(StringBuilder html, IReadOnlyList<ResultRow> elements, CultureInfo culture)
    {
        html.AppendLine("<section><h2>Tabla de elementos</h2>");
        BeginTable(html, ["Elemento", "Estado", "Contenido", "Transferidas", "Contenido medio", "Utilización",
            "Averías · tiempo", "Preparación · tiempo", "Fuera de turno"]);
        foreach (var row in elements)
        {
            RowHeader(html, row.Element);
            foreach (var cell in new[] { row.State, row.Content.ToString(culture), row.Outputs, row.MeanContent, row.Utilization,
                         row.Failures, row.Setups, row.OffShift })
                Cell(html, cell);
            html.AppendLine("</tr>");
        }
        html.AppendLine("</tbody></table></section>");
    }

    private static void WriteMachineStates(StringBuilder html, IReadOnlyList<MachineStateRow> rows, CultureInfo culture)
    {
        html.AppendLine("<section><h2>Estados de máquinas</h2>");
        if (rows.Count == 0) html.AppendLine("<p class=\"note\">No hay estados de máquinas en el período medido.</p>");
        else html.AppendLine("<p class=\"note\">Porcentajes medios del período medido.</p>");
        foreach (var row in rows)
        {
            html.Append("<figure class=\"machine\"><figcaption>").Append(Escape(row.Id)).AppendLine("</figcaption>");
            MachineBar(html, row);
            html.AppendLine("<ul class=\"legend\">");
            foreach (var slice in row.Slices)
                html.Append("<li><i style=\"--swatch:").Append(slice.Key.Color).Append("\"></i>")
                    .Append(Escape(slice.Key.Label)).Append(" <strong>")
                    .Append(Escape(slice.Fraction.ToString("P1", culture))).AppendLine("</strong></li>");
            html.AppendLine("</ul></figure>");
        }
        html.AppendLine("</section>");
    }

    private static void WriteSeries(StringBuilder html, RunSeries? series, double warmUp, CultureInfo culture)
    {
        html.AppendLine("<section><h2>Series principales</h2>");
        if (series is { Count: > 0 })
        {
            if (warmUp > 0) html.AppendLine("<p class=\"note\">La zona gris indica el calentamiento.</p>");
            for (var i = 0; i < series.Measures.Count; i++)
            {
                // The plant series and those of the project measures; element series stay in the CSV.
                if (series.Measures[i].NodeId is not null && series.Measures[i].Kind != SeriesKind.Measure) continue;
                html.Append("<figure><figcaption>").Append(Escape(series.Measures[i].Label)).AppendLine("</figcaption>");
                SeriesPlot(html, series, i, warmUp, culture);
                html.AppendLine("</figure>");
            }
        }
        else html.AppendLine("<p class=\"note\">No hay series medidas.</p>");
        html.AppendLine("</section>");
    }

    private static void WriteScenarios(StringBuilder html, ReportComparison comparison, CultureInfo culture)
    {
        var scenarios = comparison.Scenarios;
        var baseIndex = Math.Clamp(comparison.BaseIndex, 0, scenarios.Count - 1);
        var baseline = scenarios[baseIndex];
        IReadOnlyList<ScenarioMeasure> measures = [.. ScenarioMeasure.Plant, .. ScenarioComparison.ProjectMeasures(scenarios),
            .. comparison.ElementMeasure is { } element ? [element] : Array.Empty<ScenarioMeasure>()];
        html.AppendLine("<section><h2>Comparación de escenarios</h2>")
            .Append("<p>Referencia «").Append(Escape(baseline.Name)).AppendLine("». Δ indica la diferencia frente a la referencia.</p>");
        BeginTable(html, ["Escenario", "Réplicas", .. measures.Select(measure => measure.Label)]);
        for (var index = 0; index < scenarios.Count; index++)
        {
            var scenario = scenarios[index];
            RowHeader(html, scenario.Name + (index == baseIndex ? " · Base" : ""));
            Cell(html, scenario.Experiment.Replications.Count.ToString("N0", culture));
            foreach (var measure in measures)
            {
                var estimate = ScenarioComparison.EstimateOf(scenario.Experiment, measure);
                var value = ResultPresentation.Format(estimate, measure.IsPercent, measure.Unit, culture);
                html.Append("<td>").Append(Escape(value));
                if (index != baseIndex && ScenarioComparison.Compare(scenario.Experiment, baseline.Experiment, measure) is { } difference)
                {
                    var diff = ResultPresentation.Format(new Estimate(difference.Mean, difference.HalfWidth, 1),
                        measure.IsPercent, measure.Unit, culture);
                    html.Append(difference.IsClear ? "<br><strong>Δ " : "<br><span class=\"note\">Δ ")
                        .Append(Escape(diff)).Append(difference.IsClear ? "</strong>" : "</span>");
                    if (difference.HasSeedOverlap) html.Append("<br>Sin IC de la diferencia por semillas compartidas");
                }
                html.Append("</td>");
            }
            html.AppendLine("</tr>");
        }
        html.AppendLine("</tbody></table>");
        ScenarioPlot(html, comparison.Measure, scenarios, baseIndex, culture);
        html.AppendLine("</section>");
    }

    private static void Definition(StringBuilder html, string name, string value) =>
        html.Append("<div><dt>").Append(Escape(name)).Append("</dt><dd>").Append(Escape(value)).AppendLine("</dd></div>");

    private static void BeginTable(StringBuilder html, IReadOnlyList<string> headers)
    {
        html.AppendLine("<table><thead><tr>");
        foreach (var header in headers) html.Append("<th scope=\"col\">").Append(Escape(header)).Append("</th>");
        html.AppendLine("</tr></thead><tbody>");
    }

    private static void RowHeader(StringBuilder html, string name) =>
        html.Append("<tr><th scope=\"row\">").Append(Escape(name)).Append("</th>");

    private static void Cell(StringBuilder html, string value) =>
        html.Append("<td>").Append(Escape(value)).Append("</td>");

    private static string Escape(string value) => WebUtility.HtmlEncode(value);

    private const string Styles = """
        <style>
        :root{font:15px/1.45 "Segoe UI",Arial,sans-serif;color:#172b3a}
        body{margin:0;background:#fff}
        main{max-width:1080px;margin:0 auto;padding:30px 24px}
        header{border-top:4px solid #176b91;border-bottom:1px solid #bdcdd8;padding:12px 0 18px}
        header p{margin:0;color:#526575}
        h1{font-size:2rem;line-height:1.18;margin:.3rem 0 .6rem;overflow-wrap:anywhere}
        h2{font-size:1.25rem;margin:0 0 .5rem}
        section{margin:1.65rem 0}
        .note{color:#526575;font-size:.9em}
        dl{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:10px;margin:.65rem 0}
        dl div{border-top:1px solid #d9e2e8;padding:.55rem 0}
        dt{color:#526575;font-size:.9em}
        dd{font-variant-numeric:tabular-nums;font-weight:600;margin:0}
        .metrics dd{font-size:1.25em}
        table{border-collapse:collapse;width:100%;table-layout:fixed;font-size:.84em;font-variant-numeric:tabular-nums}
        th,td{border-bottom:1px solid #d9e2e8;padding:.4rem .35rem;text-align:left;vertical-align:top;overflow-wrap:anywhere}
        thead th{border-bottom:2px solid #bdcdd8}
        figure{margin:.8rem 0 1rem}
        figcaption{font-weight:600;overflow-wrap:anywhere}
        svg{display:block;width:100%;height:auto;font:12px "Segoe UI",Arial,sans-serif}
        .legend{display:flex;flex-wrap:wrap;gap:.15rem .85rem;list-style:none;padding:0;margin:.3rem 0;font-size:.82em}
        .legend i{display:inline-block;width:.7em;height:.7em;margin-right:.3em;border:1px solid var(--swatch);background:var(--swatch)}
        @media (max-width:640px){dl{grid-template-columns:repeat(2,minmax(0,1fr))}}
        @page{size:A4;margin:14mm}
        @media print{
          :root{font-size:11pt}
          main{max-width:none;margin:0;padding:0}
          h1,h2{break-after:avoid}
          header,dl,figure,tr{break-inside:avoid}
          thead{display:table-header-group}
        }
        </style>
        """;
}
