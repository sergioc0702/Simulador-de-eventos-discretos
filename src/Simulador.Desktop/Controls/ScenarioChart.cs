using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace Simulador.Desktop.Controls;

public sealed record ScenarioPoint(string Name, double Mean, double HalfWidth, bool IsBase);

public sealed class ScenarioChart : FrameworkElement
{
    public static readonly DependencyProperty PointsProperty = DependencyProperty.Register(nameof(Points),
        typeof(IReadOnlyList<ScenarioPoint>), typeof(ScenarioChart),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));
    public static readonly DependencyProperty IsPercentProperty = DependencyProperty.Register(nameof(IsPercent),
        typeof(bool), typeof(ScenarioChart), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    private static readonly Brush Accent = ColorBrush(0x17, 0x6B, 0x91);
    private static readonly Brush Ink = ColorBrush(0x17, 0x2B, 0x3A);
    private static readonly Brush Muted = ColorBrush(0x52, 0x65, 0x75);
    private static readonly Pen Grid = Edge(ColorBrush(0xE5, 0xEB, 0xF0));
    private static readonly Pen Interval = Edge(Muted);
    private static readonly Pen BaseInterval = Edge(Accent);
    private static readonly Typeface Typeface = new("Segoe UI");

    public IReadOnlyList<ScenarioPoint> Points
    {
        get => (IReadOnlyList<ScenarioPoint>?)GetValue(PointsProperty) ?? [];
        set => SetValue(PointsProperty, value);
    }
    public bool IsPercent { get => (bool)GetValue(IsPercentProperty); set => SetValue(IsPercentProperty, value); }

    protected override Size MeasureOverride(Size availableSize) => new(
        double.IsFinite(availableSize.Width) ? availableSize.Width : Math.Max(360, Points.Count * 84 + 60),
        Math.Min(176, availableSize.Height));

    protected override void OnRender(DrawingContext drawing)
    {
        drawing.DrawRectangle(Brushes.White, null, new Rect(RenderSize));
        var points = Points;
        var data = points.Where(point => double.IsFinite(point.Mean)).ToArray();
        if (data.Length == 0)
        {
            drawing.DrawText(Text("Sin datos para esta medida.", Muted), new Point(10, 10));
            return;
        }

        var multiplier = IsPercent ? 100d : 1;
        var low = Math.Min(0, data.Min(point => End(point, -1)) * multiplier);
        var high = data.Max(point => End(point, 1)) * multiplier;
        if (!double.IsFinite(low) || !double.IsFinite(high)) return;
        if (high <= low) high = low + 1;
        var ticks = SeriesChart.Ticks(low, high, 4);
        var labels = ticks.Select(tick => Text(tick.ToString("G5", CultureInfo.CurrentCulture) + (IsPercent ? " %" : ""), Muted)).ToArray();
        var left = labels.Max(label => label.Width) + 12;
        var plot = new Rect(left, 10, Math.Max(0, ActualWidth - left - 12), Math.Max(0, ActualHeight - 53));
        if (plot.Width < 40 || plot.Height < 35) return;
        double Y(double value) => plot.Bottom - (value - ticks[0]) / (ticks[^1] - ticks[0]) * plot.Height;
        for (var i = 0; i < ticks.Count; i++)
        {
            var y = Y(ticks[i]);
            drawing.DrawLine(Grid, new Point(plot.Left, y), new Point(plot.Right, y));
            drawing.DrawText(labels[i], new Point(left - 7 - labels[i].Width, y - labels[i].Height / 2));
        }

        var band = plot.Width / points.Count;
        for (var i = 0; i < points.Count; i++)
        {
            var point = points[i];
            var x = plot.Left + (i + 0.5) * band;
            var label = Text(point.Name, point.IsBase ? Accent : Ink);
            label.MaxTextWidth = Math.Max(1, band - 6);
            label.MaxLineCount = 1;
            label.Trimming = TextTrimming.CharacterEllipsis;
            drawing.DrawText(label, new Point(x - label.Width / 2, plot.Bottom + 6));
            if (point.IsBase)
            {
                var caption = Text("Base", Accent);
                drawing.DrawText(caption, new Point(x - caption.Width / 2, plot.Bottom + 22));
            }
            if (!double.IsFinite(point.Mean)) continue;
            var stroke = point.IsBase ? BaseInterval : Interval;
            if (double.IsFinite(point.HalfWidth) && point.HalfWidth > 0)
            {
                var top = Y(End(point, 1) * multiplier);
                var bottom = Y(End(point, -1) * multiplier);
                drawing.DrawLine(stroke, new Point(x, top), new Point(x, bottom));
                drawing.DrawLine(stroke, new Point(x - 4, top), new Point(x + 4, top));
                drawing.DrawLine(stroke, new Point(x - 4, bottom), new Point(x + 4, bottom));
            }
            drawing.DrawEllipse(point.IsBase ? Accent : Brushes.White, stroke, new Point(x, Y(point.Mean * multiplier)), 4, 4);
        }
    }

    private FormattedText Text(string value, Brush brush) => new(value, CultureInfo.CurrentCulture,
        FlowDirection.LeftToRight, Typeface, 11, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);

    private static double End(ScenarioPoint point, int direction)
    {
        if (!double.IsFinite(point.HalfWidth)) return point.Mean;
        var end = point.Mean + direction * point.HalfWidth;
        return double.IsFinite(end) ? end : point.Mean;
    }

    private static Brush ColorBrush(byte red, byte green, byte blue)
    {
        var brush = new SolidColorBrush(Color.FromRgb(red, green, blue));
        brush.Freeze();
        return brush;
    }

    private static Pen Edge(Brush brush)
    {
        var pen = new Pen(brush, 1.25);
        pen.Freeze();
        return pen;
    }
}
