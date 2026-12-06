using System.Windows;
using System.Windows.Media;
using Simulador.Desktop.ViewModels;

namespace Simulador.Desktop.Controls;

public sealed class HistogramChart : CourseDrawing
{
    protected override void Draw(DrawingContext context)
    {
        if (Data is not HistogramPlot { Data.Bins.Count: > 0 } histogram) return;
        var bins = histogram.Data.Bins;
        var plot = new Rect(62, 23, Math.Max(0, ActualWidth - 81), Math.Max(0, ActualHeight - 57));
        if (plot.Width <= 0 || plot.Height <= 0) return;
        var maximum = bins.Max(bin => bin.Count);
        ValueAxis(context, plot, maximum, "Piezas");
        var width = plot.Width / bins.Count;
        for (var i = 0; i < bins.Count; i++)
        {
            var bin = bins[i];
            var height = plot.Height * bin.Count / maximum;
            var area = new Rect(plot.Left + width * i, plot.Bottom - height, Math.Max(1, width - 1), height);
            context.DrawRectangle(SeriesBrush("#1F6FB2"), null, area);
            Hit(new Rect(area.X, plot.Top, area.Width, plot.Height),
                $"{Number(bin.From)} a {Number(bin.To)} s · {bin.Count:N0} piezas");
        }
        Text(context, Number(bins[0].From), plot.Left, plot.Bottom + 2, 62, muted: true);
        Text(context, Number(bins[^1].To), plot.Right - 62, plot.Bottom + 2, 62, muted: true, TextAlignment.Right);
        Text(context, histogram.Axis, plot.Left, plot.Bottom + 17, plot.Width, muted: true, TextAlignment.Center);
    }
}
