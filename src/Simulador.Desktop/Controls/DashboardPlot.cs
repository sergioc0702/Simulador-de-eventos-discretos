using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Simulador.Application;

namespace Simulador.Desktop.Controls;

public sealed class DashboardPlot : FrameworkElement
{
    public static readonly DependencyProperty CardProperty = DependencyProperty.Register(nameof(Card), typeof(DashboardCard),
        typeof(DashboardPlot), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty SamplesProperty = DependencyProperty.Register(nameof(Samples), typeof(IReadOnlyList<double>),
        typeof(DashboardPlot), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public DashboardCard? Card { get => (DashboardCard?)GetValue(CardProperty); set => SetValue(CardProperty, value); }
    public IReadOnlyList<double>? Samples { get => (IReadOnlyList<double>?)GetValue(SamplesProperty); set => SetValue(SamplesProperty, value); }

    private static readonly Brush Ink = Frozen(0, 112, 114), Pale = Frozen(222, 235, 238), Label = Frozen(64, 87, 106);
    private static Brush Frozen(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth < 100 || ActualHeight < 40 || Card == null || Samples is not { Count: > 0 } series) return;
        dc.DrawRectangle(Brushes.White, null, new Rect(RenderSize));
        var values = series.Where(double.IsFinite).ToArray();
        if (values.Length == 0) return;
        void Text(string value, double x, double y, bool right = false)
        {
            var label = new FormattedText(value, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                new Typeface("Segoe UI"), 11, Label, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.DrawText(label, new Point(right ? x - label.Width : x, y));
        }
        if (Card.Chart == DashboardChart.Ring)
        {
            var f = Math.Clamp(values[0], 0, 1);
            var r = Math.Min(ActualWidth / 5, ActualHeight / 2) - 6;
            var center = new Point(r + 8, ActualHeight / 2);
            dc.DrawEllipse(null, new Pen(f >= 1 ? Ink : Pale, 9), center, r, r);
            if (f > 0 && f < 1)
            {
                var arc = new StreamGeometry();
                using (var path = arc.Open())
                {
                    path.BeginFigure(new Point(center.X, center.Y - r), false, false);
                    path.ArcTo(new(center.X + r * Math.Sin(f * Math.Tau), center.Y - r * Math.Cos(f * Math.Tau)),
                        new Size(r, r), 0, f > .5, SweepDirection.Clockwise, true, false);
                }
                dc.DrawGeometry(null, new Pen(Ink, 9), arc);
            }
            Text($"{f:P1}  {(Card.Metric == "Use" ? "en uso" : "bloqueado")}", 2 * r + 30, center.Y - 18);
            Text($"{1 - f:P1}  restante", 2 * r + 30, center.Y + 3);
            return;
        }

        var histogram = Card.Chart == DashboardChart.Histogram;
        if (Card.Metric == "Use") values = values.Select(v => v * 100).ToArray();
        var low = values.Min();
        var high = values.Max();
        var suffix = Card.Metric == "Use" ? "%" : Card.Metric is "Rate" or "Interval" ? "/h" : "";
        if (histogram)
        {
            var bins = new double[low == high ? 1 : 10];
            foreach (var v in values) bins[low == high ? 0 : Math.Min(9, (int)((v - low) / (high - low) * 10))]++;
            values = bins;
        }
        var peak = Math.Max(0, values.Max());
        var limit = peak == 0 ? 1 : peak;
        var width = ActualWidth - 2;
        var bottom = ActualHeight - 17;
        var height = bottom - 17;
        var step = width / values.Length;
        var guide = new Pen(Pale, 1);
        dc.DrawLine(guide, new(0, 16), new(width, 16));
        dc.DrawLine(guide, new(0, bottom), new(width, bottom));
        Text($"{peak:G6}{(histogram ? " intervalos" : suffix)}", 0, 0);
        Text(histogram ? $"{low:G6}{suffix}" : "Inicio", 0, bottom + 1);
        Text(histogram ? $"{high:G6}{suffix}" : "Último intervalo", width, bottom + 1, true);
        var pen = new Pen(Ink, 1.7);
        Point? previous = null;
        for (var i = 0; i < values.Length; i++)
        {
            var h = Math.Clamp(values[i] / limit, 0, 1) * height;
            var point = new Point((i + .5) * step, bottom - h);
            if (Card.Chart == DashboardChart.Line)
            {
                if (previous is { } p) dc.DrawLine(pen, p, point);
                if (i == values.Length - 1) dc.DrawEllipse(Ink, null, point, 2, 2);
                previous = point;
            }
            else dc.DrawRectangle(Ink, null, new Rect(i * step, bottom - h, step * .88, h));
        }
    }
}
