using System.Windows;
using System.Windows.Media;
using Simulador.Desktop.ViewModels;

namespace Simulador.Desktop.Controls;

public sealed class StackedBarChart : CourseDrawing
{
    protected override void Draw(DrawingContext context)
    {
        if (Data is not StackedPlot { End: > 0, Bars.Count: > 0 } data) return;
        var plot = new Rect(62, 23, Math.Max(0, ActualWidth - 82), Math.Max(0, ActualHeight - 52));
        if (plot.Width <= 0 || plot.Height <= 0) return;
        var maximum = data.Bars.Max(Total);
        if (maximum <= 0) maximum = 1;
        if (data.TimeAxis) VerticalGrid(context, plot, data.End, data.WarmUp);
        ValueAxis(context, plot, maximum, data.Axis);
        var labelEvery = Math.Max(1, (int)Math.Ceiling(data.Bars.Count / Math.Max(1, plot.Width / 100)));
        var index = 0;
        foreach (var bar in Visible(data, plot.Width))
        {
            var x = plot.Left + plot.Width * bar.Start / data.End;
            var span = plot.Width * (bar.End - bar.Start) / data.End;
            var width = Math.Max(1, span - (data.TimeAxis ? 1 : Math.Min(span / 3, 12)));
            var y = plot.Bottom;
            foreach (var (value, color, label) in bar.Segments)
            {
                if (!double.IsFinite(value) || value <= 0) continue;
                var height = value / maximum * plot.Height;
                var segment = new Rect(x, y - height, width, height);
                context.DrawRectangle(SeriesBrush(color), null, segment);
                Hit(segment, $"{bar.Label}\n{label}: {Number(value)}");
                y -= height;
            }
            if (!data.TimeAxis && index++ % labelEvery == 0)
                Text(context, bar.Label, x, plot.Bottom + 4, Math.Min(100, plot.Right - x), muted: true);
        }
        if (data.TimeAxis) TimeLabels(context, plot, data.End, plot.Bottom + 4);
    }

    private static double Total(CourseBar bar) => bar.Segments.Where(segment => double.IsFinite(segment.Value)).Sum(segment => segment.Value);

    private static IEnumerable<CourseBar> Visible(StackedPlot data, double width)
    {
        if (data.Bars.Count <= width) return data.Bars;
        return PeakBands(data, width);
    }

    // Multiple bars at the same pixel share the peak of that band. The table retains each original value.
    private static IEnumerable<CourseBar> PeakBands(StackedPlot data, double width)
    {
        CourseBar? peak = null;
        var peakTotal = 0d;
        var previous = -1;
        foreach (var bar in data.Bars)
        {
            var pixel = (int)(bar.Start / data.End * width);
            var total = Total(bar);
            if (pixel != previous)
            {
                if (peak is not null) yield return peak;
                (peak, peakTotal, previous) = (bar, total, pixel);
            }
            else if (total > peakTotal) (peak, peakTotal) = (bar, total);
        }
        if (peak is not null) yield return peak;
    }
}
