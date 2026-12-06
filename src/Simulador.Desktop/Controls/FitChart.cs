using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Simulador.Desktop.ViewModels;

namespace Simulador.Desktop.Controls;

/// <summary>
/// The histogram of the pasted values in % per bar, with the selected family on top: its density scaled to a bar
/// for a continuous family, one dot per bar for a discrete one. Pointing at a bar compares both shares.
/// </summary>
public sealed class FitChart : FrameworkElement
{
    public static readonly DependencyProperty HistogramProperty = DependencyProperty.Register(nameof(Histogram),
        typeof(FitHistogram), typeof(FitChart), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnDataChanged));
    public static readonly DependencyProperty ShapeProperty = DependencyProperty.Register(nameof(Shape),
        typeof(FitShape), typeof(FitChart), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty ModelLabelProperty = DependencyProperty.Register(nameof(ModelLabel),
        typeof(string), typeof(FitChart), new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty EmptyTextProperty = DependencyProperty.Register(nameof(EmptyText),
        typeof(string), typeof(FitChart), new FrameworkPropertyMetadata("Sin datos para dibujar.", FrameworkPropertyMetadataOptions.AffectsRender));

    private const double Header = 24;
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");
    private static readonly Brush Ink = Frozen(0x17, 0x27, 0x20);
    private static readonly Brush Muted = Frozen(0x4B, 0x63, 0x57);
    private static readonly Brush Bar = Frozen(0xB4, 0xC6, 0xBA);
    private static readonly Brush HoverBar = Frozen(0x86, 0xA2, 0x90);
    private static readonly Brush Model = Frozen(0x26, 0x58, 0x44);
    private static readonly Pen GridLine = FrozenPen(Frozen(0xE3, 0xEA, 0xE5), 1);
    private static readonly Pen Axis = FrozenPen(Frozen(0x9B, 0xAF, 0xA2), 1);
    private static readonly Pen Curve = FrozenPen(Model, 2, round: true);
    private static readonly Pen Ring = FrozenPen(Brushes.White, 1.5);
    private static readonly Typeface Face = new("Segoe UI");

    private int? _hover;
    private Rect _plot;
    private double _top;

    public FitHistogram? Histogram { get => (FitHistogram?)GetValue(HistogramProperty); set => SetValue(HistogramProperty, value); }
    public FitShape? Shape { get => (FitShape?)GetValue(ShapeProperty); set => SetValue(ShapeProperty, value); }
    public string ModelLabel { get => (string)GetValue(ModelLabelProperty); set => SetValue(ModelLabelProperty, value); }
    public string EmptyText { get => (string)GetValue(EmptyTextProperty); set => SetValue(EmptyTextProperty, value); }

    /// <summary>What the pointed bar holds, such as «2 s: 30 % de los datos · modelo 26,1 %»; null when no bar is pointed.</summary>
    internal string? HoverText => _hover is { } bar && Histogram is { } histogram && bar < histogram.Count ? Describe(histogram, Shape, bar) : null;

    internal void Highlight(int? bar)
    {
        if (_hover == bar) return;
        _hover = bar;
        InvalidateVisual();
    }

    protected override Size MeasureOverride(Size availableSize) => new(
        double.IsFinite(availableSize.Width) ? availableSize.Width : 520,
        double.IsFinite(availableSize.Height) ? Math.Min(availableSize.Height, 320) : 240);

    protected override void OnRender(DrawingContext drawing)
    {
        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        drawing.DrawRectangle(Brushes.White, null, new Rect(RenderSize));
        _plot = Rect.Empty;
        if (Histogram is not { Count: > 0 } histogram)
        {
            var empty = Text(EmptyText, Muted, dpi);
            empty.MaxTextWidth = Math.Max(1, ActualWidth - 24);
            drawing.DrawText(empty, new Point(Math.Max(12, (ActualWidth - empty.Width) / 2), Math.Max(8, (ActualHeight - empty.Height) / 2)));
            return;
        }

        var shape = Shape is { } candidate && candidate.Shares.Count == histogram.Count ? candidate : null;
        var tallest = histogram.Shares.Max();
        var model = shape is null ? 0
            : shape.Discrete ? shape.Shares.Max()
            : shape.Curve.Select(point => point.Y).Where(double.IsFinite).DefaultIfEmpty(0).Max();
        var yTicks = SeriesChart.Ticks(0, Math.Max(tallest, Math.Min(model, 1.6 * tallest)), 4);
        _top = yTicks[^1];
        var yStep = yTicks.Count > 1 ? yTicks[1] - yTicks[0] : _top;
        var yLabels = yTicks.Select(tick => Text(TickLabel(tick, yStep) + " %", Muted, dpi)).ToArray();
        var left = yLabels.Max(label => label.Width) + 12;
        _plot = new Rect(left, Header + 8, Math.Max(0, ActualWidth - left - 14), Math.Max(0, ActualHeight - Header - 8 - 40));
        if (_plot.Width < 60 || _plot.Height < 40) { _plot = Rect.Empty; return; }

        for (var i = 0; i < yTicks.Count; i++)
        {
            var y = Y(yTicks[i]);
            if (i > 0) drawing.DrawLine(GridLine, new Point(_plot.Left, y), new Point(_plot.Right, y));
            drawing.DrawText(yLabels[i], new Point(left - 8 - yLabels[i].Width, y - yLabels[i].Height / 2));
        }

        for (var bar = 0; bar < histogram.Count; bar++)
        {
            var x0 = X(histogram, histogram.Edge(bar));
            var x1 = X(histogram, histogram.Edge(bar + 1));
            var gap = x1 - x0 > 6 ? 2 : x1 - x0 > 3 ? 1 : 0;
            var top = Y(histogram.Shares[bar]);
            if (_plot.Bottom - top > 0)
                drawing.DrawRectangle(bar == _hover ? HoverBar : Bar, null, new Rect(x0 + gap / 2d, top, Math.Max(0.5, x1 - x0 - gap), _plot.Bottom - top));
        }
        drawing.DrawLine(Axis, new Point(_plot.Left, _plot.Bottom + 0.5), new Point(_plot.Right, _plot.Bottom + 0.5));

        if (shape is not null)
        {
            drawing.PushClip(new RectangleGeometry(new Rect(_plot.Left - 6, _plot.Top - 6, _plot.Width + 12, _plot.Height + 6.5)));
            if (shape.Discrete) DrawDots(drawing, histogram, shape);
            else DrawCurve(drawing, histogram, shape);
            drawing.Pop();
        }

        DrawXAxis(drawing, histogram, dpi);
        DrawHeader(drawing, histogram, shape, dpi);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var position = e.GetPosition(this);
        if (Histogram is not { Count: > 0 } histogram || _plot.IsEmpty || !_plot.Contains(position)) { Highlight(null); return; }
        var value = histogram.Start + (position.X - _plot.Left) / _plot.Width * (histogram.End - histogram.Start);
        Highlight(Math.Clamp((int)Math.Floor((value - histogram.Start) / histogram.Width), 0, histogram.Count - 1));
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        Highlight(null);
    }

    private double X(FitHistogram histogram, double value) =>
        _plot.Left + (value - histogram.Start) / (histogram.End - histogram.Start) * _plot.Width;

    private double Y(double share) => _plot.Bottom - Math.Clamp(share / _top, 0, 1.03) * _plot.Height;

    private void DrawCurve(DrawingContext drawing, FitHistogram histogram, FitShape shape)
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            var open = false;
            foreach (var point in shape.Curve)
            {
                if (double.IsNaN(point.Y)) { open = false; continue; }
                var at = new Point(X(histogram, point.X), Y(point.Y));
                if (open) context.LineTo(at, true, true);
                else { context.BeginFigure(at, false, false); open = true; }
            }
        }
        geometry.Freeze();
        drawing.DrawGeometry(null, Curve, geometry);
    }

    private void DrawDots(DrawingContext drawing, FitHistogram histogram, FitShape shape)
    {
        for (var bar = 0; bar < histogram.Count; bar++)
        {
            var center = new Point(X(histogram, histogram.Edge(bar) + histogram.Width / 2), Y(shape.Shares[bar]));
            drawing.DrawEllipse(Model, Ring, center, 4, 4);
        }
    }

    private void DrawXAxis(DrawingContext drawing, FitHistogram histogram, double dpi)
    {
        var ticks = SeriesChart.Ticks(histogram.Start, histogram.End, Math.Max(2, (int)(_plot.Width / 90)))
            .Where(tick => tick >= histogram.Start - 1e-9 && tick <= histogram.End + 1e-9)
            .Where(tick => !histogram.WholeValues || Math.Abs(tick - Math.Round(tick)) < 1e-9)
            .ToArray();
        var step = ticks.Length > 1 ? ticks[1] - ticks[0] : 1;
        var title = Text("Tiempo (s)", Muted, dpi);
        var rightmost = _plot.Right - title.Width - 12;
        foreach (var tick in ticks)
        {
            var x = X(histogram, tick);
            var label = Text(TickLabel(tick, step), Muted, dpi);
            var at = Math.Clamp(x - label.Width / 2, 0, ActualWidth - label.Width);
            if (at + label.Width > rightmost) continue;
            drawing.DrawLine(Axis, new Point(x, _plot.Bottom + 1), new Point(x, _plot.Bottom + 5));
            drawing.DrawText(label, new Point(at, _plot.Bottom + 7));
        }
        drawing.DrawText(title, new Point(_plot.Right - title.Width, _plot.Bottom + 7));
    }

    private void DrawHeader(DrawingContext drawing, FitHistogram histogram, FitShape? shape, double dpi)
    {
        var x = ActualWidth - 10;
        if (shape is not null && ModelLabel.Length > 0)
        {
            var label = Text(ModelLabel, Ink, dpi);
            x -= label.Width;
            drawing.DrawText(label, new Point(x, (Header - label.Height) / 2 + 2));
            x -= 8;
            var middle = Header / 2 + 2;
            if (shape.Discrete) drawing.DrawEllipse(Model, Ring, new Point(x - 6, middle), 4, 4);
            else drawing.DrawLine(Curve, new Point(x - 16, middle), new Point(x, middle));
            x -= 30;
        }
        var data = Text("Datos", Ink, dpi);
        x -= data.Width;
        drawing.DrawText(data, new Point(x, (Header - data.Height) / 2 + 2));
        drawing.DrawRectangle(Bar, null, new Rect(x - 18, Header / 2 - 3, 12, 10));

        var readout = Text(HoverText ?? "Señala una barra para comparar los datos con la familia.", _hover is null ? Muted : Ink, dpi);
        readout.MaxTextWidth = Math.Max(1, x - 30 - 10);
        readout.MaxLineCount = 1;
        readout.Trimming = TextTrimming.CharacterEllipsis;
        drawing.DrawText(readout, new Point(10, (Header - readout.Height) / 2 + 2));
    }

    private static string Describe(FitHistogram histogram, FitShape? shape, int bar)
    {
        var low = histogram.Edge(bar);
        var high = histogram.Edge(bar + 1);
        var range = !histogram.WholeValues ? $"De {Number(low)} a {Number(high)} s"
            : histogram.Width == 1 ? $"{Number(low + 0.5)} s"
            : $"De {Number(Math.Ceiling(low))} a {Number(Math.Floor(high))} s";
        var text = $"{range}: {histogram.Shares[bar].ToString("G3", Spanish)} % de los datos";
        return shape is null || shape.Shares.Count != histogram.Count ? text : $"{text} · modelo {shape.Shares[bar].ToString("G3", Spanish)} %";
    }

    private static string Number(double value) => Math.Abs(value) >= 1000 ? value.ToString("N0", Spanish) : value.ToString("G4", Spanish);

    /// <summary>As many decimals as the step needs, so every tick reads the same way.</summary>
    private static string TickLabel(double value, double step)
    {
        var decimals = 0;
        while (decimals < 6 && Math.Abs(step * Math.Pow(10, decimals) - Math.Round(step * Math.Pow(10, decimals))) > 1e-9 * Math.Pow(10, decimals)) decimals++;
        return Math.Round(value, decimals).ToString("N" + decimals.ToString(CultureInfo.InvariantCulture), Spanish);
    }

    private static void OnDataChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e) => ((FitChart)sender)._hover = null;

    private static FormattedText Text(string text, Brush brush, double dpi) =>
        new(text, Spanish, FlowDirection.LeftToRight, Face, 12, brush, dpi);

    private static SolidColorBrush Frozen(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    private static Pen FrozenPen(Brush brush, double thickness, bool round = false)
    {
        var pen = new Pen(brush, thickness);
        if (round) { pen.LineJoin = PenLineJoin.Round; pen.StartLineCap = PenLineCap.Round; pen.EndLineCap = PenLineCap.Round; }
        pen.Freeze();
        return pen;
    }
}
