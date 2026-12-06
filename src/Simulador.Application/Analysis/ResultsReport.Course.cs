using System.Globalization;
using System.Text;
using Simulador.Application.Execution;
using Simulador.Engine;
using Simulador.Engine.Recording;
using Simulador.Model;

namespace Simulador.Application.Analysis;

public static partial class ResultsReport
{
    private static void WriteCourseCharts(StringBuilder html, SimulationProject project, NetworkSnapshot snapshot,
        ExperimentResult experiment, RunRecording recording, CultureInfo culture)
    {
        html.AppendLine("<section><h2>Gráficas de la corrida observada</h2>");
        if (experiment.Replications.Count > 1)
            CourseNote(html, "Las figuras y la tabla por elemento corresponden a la primera réplica.");
        CourseGantt(html, snapshot, experiment.WarmUp, recording, culture);
        CourseHistogram(html, recording, experiment.WarmUp, culture);
        CourseOutput(html, project, recording, experiment, culture);
        CourseFlow(html, CourseCharts.Flow(recording, project.Network));
        CourseCosts(html, experiment, culture);
        html.AppendLine("</section>");
    }

    private static void CourseGantt(StringBuilder html, NetworkSnapshot snapshot, double warmUp,
        RunRecording recording, CultureInfo culture)
    {
        const string title = "Estados de las máquinas en el tiempo";
        const int left = 148, right = 700, top = 14, rowHeight = 22;
        var all = CourseCharts.Gantt(recording, snapshot.Nodes.Where(node => node.Kind == FlowNodeKind.Processor).Select(node => node.Id));
        var rows = all.OrderByDescending(row => row.Bars.Where(bar => bar.State.State is MachineLight.Down or MachineLight.Blocked)
            .Sum(bar => bar.End - bar.Start)).Take(30).ToArray();
        BeginFigure(html, title, recording.SpansCutAt, culture);
        if (all.Count > rows.Length)
            CourseNote(html, $"Se muestran {rows.Length} de {all.Count} máquinas. Se priorizan las que pasaron más tiempo bloqueadas o averiadas.");
        if (rows.Length == 0) CourseNote(html, "Esta planta no tiene máquinas registradas.");
        else
        {
            var end = Math.Max(snapshot.Time, double.Epsilon);
            var bottom = top + rowHeight * rows.Length;
            double X(double time) => left + (right - left) * (time / end);
            BeginGraphic(html, 720, bottom + 24, title);
            if (warmUp > 0)
                CourseRect(html, left, top, X(Math.Min(warmUp, end)) - left, bottom - top, "#EEF2F5");
            for (var i = 0; i <= 4; i++)
            {
                var time = end * (i / 4d);
                var x = X(time);
                Line(html, x, top, x, bottom, "#E5EBF0");
                Label(html, x, bottom + 15, Number(time, culture) + " s", "middle");
            }
            for (var i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                var y = top + i * rowHeight;
                html.AppendLine("<g class=\"course-gantt-row\">");
                Label(html, left - 8, y + 14, Compact(row.Id), "end");
                foreach (var bar in CourseCharts.VisibleBars(row.Bars, end, right - left))
                {
                    var x = X(bar.Start);
                    CourseRect(html, x, y + 2, Math.Max(0.7, X(bar.End) - x), rowHeight - 5, bar.State.Color,
                        $"{row.Id} · {bar.State.Label} · {Number(bar.Start, culture)} a {Number(bar.End, culture)} s");
                }
                html.AppendLine("</g>");
            }
            html.AppendLine("</svg>");
            var present = rows.SelectMany(row => row.Bars).Select(bar => bar.State).ToHashSet();
            CourseLegend(html, MachineStates.Keys.Where(present.Contains).Select(key => (key.Label, key.Color)));
        }
        html.AppendLine("</figure>");
    }

    private static void CourseHistogram(StringBuilder html, RunRecording recording, double warmUp, CultureInfo culture)
    {
        const string title = "Tiempo en el sistema";
        const int left = 66, right = 700, top = 17, bottom = 145;
        var histogram = CourseCharts.Histogram(recording.Completions.Where(part => part.Completed >= warmUp)
            .Select(part => part.Completed - part.Created).ToArray());
        BeginFigure(html, title, recording.CompletionsCutAt, culture);
        if (histogram.Count == 0) CourseNote(html, "Aún no hay piezas terminadas en el período medido.");
        else
        {
            CourseNote(html, $"{histogram.Count:N0} piezas del período medido · Media {Number(histogram.Mean, culture)} s · P50 {Number(histogram.P50, culture)} s · P90 {Number(histogram.P90, culture)} s · P95 {Number(histogram.P95, culture)} s.");
            var maximum = histogram.Bins.Max(bin => bin.Count);
            BeginGraphic(html, 720, 172, title);
            CourseValueAxis(html, left, top, right, bottom, maximum, "Piezas", culture);
            var width = (right - left) / (double)histogram.Bins.Count;
            for (var i = 0; i < histogram.Bins.Count; i++)
            {
                var bin = histogram.Bins[i];
                var height = (bottom - top) * (bin.Count / (double)maximum);
                var x = left + i * width;
                var barWidth = width - 1;
                if (histogram.Bins.Count == 1) { x += width / 3; barWidth = width / 3; }
                CourseRect(html, x, bottom - height, barWidth, height, "#1F6FB2",
                    $"{Number(bin.From, culture)} a {Number(bin.To, culture)} s · {bin.Count:N0} piezas");
            }
            if (histogram.Bins.Count == 1)
                Label(html, (left + right) / 2, bottom + 16, Number(histogram.Bins[0].From, culture) + " s", "middle");
            else
            {
                Label(html, left, bottom + 16, Number(histogram.Bins[0].From, culture) + " s", "start");
                Label(html, right, bottom + 16, Number(histogram.Bins[^1].To, culture) + " s", "end");
            }
            html.AppendLine("</svg>");
        }
        html.AppendLine("</figure>");
    }

    private static void CourseOutput(StringBuilder html, SimulationProject project, RunRecording recording,
        ExperimentResult experiment, CultureInfo culture)
    {
        const string title = "Salida por hora y por tipo";
        const int left = 66, right = 700, top = 17, bottom = 145;
        var output = CourseCharts.OutputByPeriod(recording, experiment.Horizon, experiment.WarmUp);
        BeginFigure(html, title, recording.CompletionsCutAt, culture);
        var occupied = output.Rows.Where(row => row.Counts.Count > 0).ToArray();
        if (occupied.Length == 0) CourseNote(html, "Aún no hay piezas terminadas en el período medido.");
        else
        {
            var types = project.Network.Types.ToDictionary(type => type.Type);
            string Name(int type) => types.GetValueOrDefault(type)?.Name ?? $"Tipo {type}";
            string Color(int type) => CoursePalette.TypeColor(types.GetValueOrDefault(type), type);
            long Total(OutputRow row) => row.Counts.Values.Sum();
            var maximum = occupied.Max(Total);
            double X(double time) => left + (right - left) * (time / output.Horizon);
            CourseNote(html, $"Intervalos de {Number(output.Period, culture)} s del período medido.");
            BeginGraphic(html, 720, 172, title);
            if (output.WarmUp > 0)
                CourseRect(html, left, top, X(output.WarmUp) - left, bottom - top, "#EEF2F5");
            CourseValueAxis(html, left, top, right, bottom, maximum, "Piezas", culture);
            foreach (var row in occupied.GroupBy(row => (int)X(row.Start)).Select(group => group.MaxBy(Total)!))
            {
                var x = X(row.Start);
                var width = Math.Max(1, X(row.End) - x - 1);
                var y = (double)bottom;
                foreach (var (type, count) in row.Counts.OrderBy(pair => pair.Key))
                {
                    var height = (bottom - top) * (count / (double)maximum);
                    y -= height;
                    CourseRect(html, x, y, width, height, Color(type),
                        $"{Name(type)} · {count:N0} piezas · {Number(row.Start, culture)} a {Number(row.End, culture)} s");
                }
            }
            Label(html, left, bottom + 16, "0 s", "start");
            Label(html, right, bottom + 16, Number(output.Horizon, culture) + " s", "end");
            html.AppendLine("</svg>");
            CourseLegend(html, output.Types.Select(type => (Name(type), Color(type))));
        }
        html.AppendLine("</figure>");
    }

    private static void CourseFlow(StringBuilder html, FlowDiagram flow)
    {
        const string title = "Flujo entre elementos";
        html.Append("<figure><figcaption>").Append(title).AppendLine("</figcaption>");
        if (flow.Links.Count == 0) CourseNote(html, "Aún no hay transferencias.");
        else
        {
            var columns = flow.Nodes.GroupBy(node => node.Depth).ToArray();
            var highest = Math.Max(1, columns.Max(column => column.Key));
            var height = Math.Max(105, columns.Max(column => column.Count()) * 27 + 22);
            var scale = Math.Min(28, (height - 22) / columns.Max(column => column.Count()) * 0.65) / Math.Max(1, flow.Nodes.Max(node => node.Count));
            var anchors = new Dictionary<string, (double X, double Middle, double Height)>(StringComparer.Ordinal);
            foreach (var column in columns)
            {
                var i = 0;
                foreach (var node in column)
                    anchors[node.Id] = (23 + column.Key * 590d / highest,
                        11 + (i++ + 0.5) * (height - 22) / column.Count(), Math.Max(2, node.Count * scale));
            }
            BeginGraphic(html, 720, height, title);
            var incoming = flow.Nodes.ToDictionary(node => node.Id, node => node.Count, StringComparer.Ordinal);
            var outgoing = flow.Links.GroupBy(link => link.From).ToDictionary(group => group.Key, group => group.Sum(link => link.Count));
            var sent = new Dictionary<string, long>();
            var received = new Dictionary<string, long>();
            foreach (var link in flow.Links)
            {
                var from = anchors[link.From];
                var to = anchors[link.To];
                var x1 = from.X + 8;
                var middle = (x1 + to.X) / 2;
                var y1 = from.Middle + from.Height * ((sent.GetValueOrDefault(link.From) + link.Count / 2d) / outgoing[link.From] - 0.5);
                var y2 = to.Middle + to.Height * ((received.GetValueOrDefault(link.To) + link.Count / 2d) / Math.Max(1, incoming[link.To]) - 0.5);
                sent[link.From] = sent.GetValueOrDefault(link.From) + link.Count;
                received[link.To] = received.GetValueOrDefault(link.To) + link.Count;
                Graphic(html, $"<path d=\"M{x1:F3},{y1:F3} C{middle:F3},{y1:F3} {middle:F3},{y2:F3} {to.X:F3},{y2:F3}\" fill=\"none\" stroke=\"#A7BDCA\" stroke-width=\"{Math.Max(1, link.Count * scale):F3}\"><title>{Escape($"{link.From} → {link.To} · {link.Count:N0} piezas")}</title></path>");
            }
            foreach (var node in flow.Nodes)
            {
                var anchor = anchors[node.Id];
                CourseRect(html, anchor.X, anchor.Middle - anchor.Height / 2, 8, anchor.Height, "#1F6FB2", node.Id);
                Label(html, anchor.X + 11, anchor.Middle + 4, Compact(node.Id, 14), "start");
            }
            html.AppendLine("</svg>");
        }
        html.AppendLine("</figure>");
    }

    private static void CourseCosts(StringBuilder html, ExperimentResult experiment, CultureInfo culture)
    {
        html.AppendLine("<h3>Costos</h3>");
        if (experiment.Replications.FirstOrDefault()?.Costs is not { } costs)
        {
            CourseNote(html, "No hay costos configurados para esta corrida.");
            return;
        }
        CourseNote(html, $"Costo total {Number(costs.Total, culture)} · Por pieza terminada {Number(costs.PerCompletedPart, culture)}. Importes del período medido en las unidades del modelo.");
        if (experiment.Summary.CostTotal.Samples > 1)
            CourseNote(html, $"Costo medio por réplica {ResultPresentation.Format(experiment.Summary.CostTotal, false, "", culture)} · Por pieza {ResultPresentation.Format(experiment.Summary.CostPerPart, false, "", culture)}.");
        BeginTable(html, ["Elemento", "Costo", "Detalle"]);
        foreach (var row in costs.Rows)
        {
            RowHeader(html, row.Id);
            Cell(html, Number(row.Amount, culture));
            Cell(html, row.Detail);
            html.AppendLine("</tr>");
        }
        html.AppendLine("</tbody></table>");
    }

    private static void BeginFigure(StringBuilder html, string title, double? cut, CultureInfo culture)
    {
        html.Append("<figure><figcaption>").Append(Escape(title)).AppendLine("</figcaption>");
        if (cut is { } at)
            CourseNote(html, $"Registro recortado en t = {Number(at, culture)} s. Se muestran los datos hasta ese instante.");
    }

    private static void CourseNote(StringBuilder html, string text) =>
        html.Append("<p class=\"note\">").Append(Escape(text)).AppendLine("</p>");

    private static string Number(double value, CultureInfo culture) => double.IsNaN(value) ? "—" : ResultPresentation.Number(value, culture);

    private static string Compact(string text, int length = 22) => text.Length <= length ? text : text[..(length - 1)] + "…";

    private static void CourseRect(StringBuilder html, double x, double y, double width, double height, string color, string? hint = null)
    {
        Graphic(html, $"<rect x=\"{x:F3}\" y=\"{y:F3}\" width=\"{width:F3}\" height=\"{height:F3}\" fill=\"{color}\">");
        if (hint is not null) html.Append("<title>").Append(Escape(hint)).AppendLine("</title>");
        html.AppendLine("</rect>");
    }

    private static void CourseLegend(StringBuilder html, IEnumerable<(string Label, string Color)> series)
    {
        var entries = series.ToArray();
        if (entries.Length < 2) return;
        html.AppendLine("<ul class=\"legend\">");
        foreach (var (label, color) in entries)
            html.Append("<li><i style=\"--swatch:").Append(color).Append("\"></i>").Append(Escape(label)).AppendLine("</li>");
        html.AppendLine("</ul>");
    }

    private static void CourseValueAxis(StringBuilder html, double left, double top, double right, double bottom,
        double maximum, string unit, CultureInfo culture)
    {
        Label(html, left, top - 6, unit, "start");
        for (var i = 0; i <= 4; i++)
        {
            var fraction = i / 4d;
            var y = bottom - (bottom - top) * fraction;
            Line(html, left, y, right, y, "#E5EBF0");
            Label(html, left - 6, y + 4, Number(maximum * fraction, culture), "end");
        }
    }
}
