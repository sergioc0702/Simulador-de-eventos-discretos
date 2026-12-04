using System.Globalization;
using System.Text;
using Simulador.Application.Execution;

namespace Simulador.Application.Analysis;

public static partial class ResultsReport
{
    private static void MachineBar(StringBuilder html, MachineStateRow row)
    {
        const int width = 720;
        BeginGraphic(html, width, 14, $"Estados de {row.Id}");
        var left = 0d;
        foreach (var slice in row.Slices)
        {
            if (slice.Fraction <= 0) continue;
            var size = slice.Fraction * width;
            Graphic(html, $"<rect x=\"{left:F3}\" y=\"0\" width=\"{size:F3}\" height=\"14\" fill=\"{slice.Key.Color}\" />");
            left += size;
        }
        html.AppendLine("</svg>");
    }

    private static void SeriesPlot(StringBuilder html, RunSeries series, int index, double warmUp, CultureInfo culture)
    {
        const int left = 68, right = 698, top = 10, bottom = 115;
        var values = series.Values[index];
        var peak = Math.Max(1e-12, values.Where(double.IsFinite).DefaultIfEmpty(1).Max());
        double X(double time) => left + time / series.Horizon * (right - left);
        double Y(double value) => bottom - value / peak * (bottom - top);
        BeginGraphic(html, 720, 145, $"{series.Measures[index].Label} durante la corrida");
        if (warmUp > 0)
            Graphic(html, $"<rect x=\"{left}\" y=\"{top}\" width=\"{X(Math.Min(warmUp, series.Horizon)) - left:F3}\" height=\"{bottom - top}\" fill=\"#eef2f5\" />");

        for (var mark = 0; mark <= 4; mark++)
        {
            var y = bottom - (bottom - top) * mark / 4d;
            Line(html, left, y, right, y, "#d9e2e8");
            Label(html, left - 6, y + 4, ResultPresentation.Number(peak * (mark / 4d), culture), "end");
        }
        Label(html, left, bottom + 18, "0 s", "start");
        Label(html, right, bottom + 18, ResultPresentation.Number(series.Horizon, culture) + " s", "end");

        var started = false;
        var path = new StringBuilder();
        for (var i = 0; i < values.Count; i++)
        {
            if (!double.IsFinite(values[i])) { started = false; continue; }
            var x = X((series.Start(i) + series.End(i)) / 2);
            var y = Y(Math.Clamp(values[i], 0, peak));
            path.Append(FormattableString.Invariant($"{(started ? 'L' : 'M')}{x:F3},{y:F3} "));
            if (!started && (i + 1 == values.Count || !double.IsFinite(values[i + 1]))) Dot(html, x, y, "#176b91");
            started = true;
        }
        html.Append("<path d=\"").Append(path).AppendLine("\" fill=\"none\" stroke=\"#176b91\" stroke-width=\"2\" />");
        html.AppendLine("</svg>");
    }

    private static void ScenarioPlot(StringBuilder html, ScenarioMeasure measure, IReadOnlyList<Scenario> scenarios, int baseIndex, CultureInfo culture)
    {
        const int left = 172, right = 698;
        var estimates = scenarios.Select(scenario => ScenarioComparison.EstimateOf(scenario.Experiment, measure)).ToArray();
        double Bound(Estimate estimate, int sign)
        {
            var value = estimate.Mean + (double.IsFinite(estimate.HalfWidth) ? sign * estimate.HalfWidth : 0);
            return double.IsFinite(value) ? value : estimate.Mean;
        }
        var low = Math.Min(0, estimates.Select(estimate => Bound(estimate, -1)).Where(double.IsFinite).DefaultIfEmpty(0).Min());
        var high = Math.Max(0, estimates.Select(estimate => Bound(estimate, 1)).Where(double.IsFinite).DefaultIfEmpty(1).Max());
        if (high <= low) high = low + 1;
        double X(double value) => left + ((value / 2 - low / 2) / (high / 2 - low / 2)) * (right - left);
        string Tick(double value) => measure.IsPercent ? value.ToString("P1", culture) : ResultPresentation.Number(value, culture);

        for (var start = 0; start < scenarios.Count; start += 12)
        {
            var count = Math.Min(12, scenarios.Count - start);
            var baseY = 18 + count * 24;
            html.Append("<figure><figcaption>").Append(Escape(measure.Label)).AppendLine(" · media e IC 95 %</figcaption>");
            BeginGraphic(html, 720, baseY + 31, $"Comparación de escenarios por {measure.Label}");
            for (var mark = 0; mark <= 4; mark++)
            {
                var ratio = mark / 4d;
                var x = left + ratio * (right - left);
                Line(html, x, 6, x, baseY, "#d9e2e8");
                Label(html, x, baseY + 16, Tick(low * (1 - ratio) + high * ratio), "middle");
            }
            for (var item = 0; item < count; item++)
            {
                var index = start + item;
                var y = 18 + item * 24;
                var name = scenarios[index].Name;
                var estimate = estimates[index];
                var color = index == baseIndex ? "#176b91" : "#526575";
                Label(html, left - 10, y + 4, name.Length > 22 ? name[..21] + "…" : name, "end");
                if (!double.IsFinite(estimate.Mean)) continue;
                if (double.IsFinite(estimate.HalfWidth) && estimate.HalfWidth > 0)
                {
                    var lo = X(Bound(estimate, -1));
                    var hi = X(Bound(estimate, 1));
                    Line(html, lo, y, hi, y, color);
                    Line(html, lo, y - 4, lo, y + 4, color);
                    Line(html, hi, y - 4, hi, y + 4, color);
                }
                Dot(html, X(estimate.Mean), y, color);
            }
            html.AppendLine("</svg></figure>");
        }
    }

    private static void BeginGraphic(StringBuilder html, int width, int height, string title) =>
        Graphic(html, $"<svg viewBox=\"0 0 {width} {height}\" role=\"img\" aria-label=\"{Escape(title)}\"><title>{Escape(title)}</title>");

    private static void Label(StringBuilder html, double x, double y, string label, string anchor) =>
        Graphic(html, $"<text x=\"{x:F3}\" y=\"{y:F3}\" text-anchor=\"{anchor}\" fill=\"#172b3a\">{Escape(label)}</text>");

    private static void Line(StringBuilder html, double x1, double y1, double x2, double y2, string color) =>
        Graphic(html, $"<line x1=\"{x1:F3}\" y1=\"{y1:F3}\" x2=\"{x2:F3}\" y2=\"{y2:F3}\" stroke=\"{color}\" />");

    private static void Dot(StringBuilder html, double x, double y, string color) =>
        Graphic(html, $"<circle cx=\"{x:F3}\" cy=\"{y:F3}\" r=\"3.5\" fill=\"{color}\" />");

    private static void Graphic(StringBuilder html, FormattableString markup) =>
        html.AppendLine(FormattableString.Invariant(markup));
}
