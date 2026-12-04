using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Simulador.Application.Execution;

namespace Simulador.Desktop.Controls;

/// <summary>
/// One measure of a <see cref="RunSeries"/> as a line over simulated time: a point per interval at its
/// middle, the warm-up shaded, and the interval under the pointer (or chosen with the arrow keys) read
/// out next to a vertical hairline. Utilizations are drawn in %.
/// </summary>
public sealed class SeriesChart : FrameworkElement
{
    public static readonly DependencyProperty SeriesProperty = DependencyProperty.Register(nameof(Series), typeof(RunSeries), typeof(SeriesChart),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnDataChanged));
    public static readonly DependencyProperty MeasureIndexProperty = DependencyProperty.Register(nameof(MeasureIndex), typeof(int), typeof(SeriesChart),
        new FrameworkPropertyMetadata(-1, FrameworkPropertyMetadataOptions.AffectsRender, OnDataChanged));
    public static readonly DependencyProperty WarmUpProperty = DependencyProperty.Register(nameof(WarmUp), typeof(double), typeof(SeriesChart),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty PreviewProperty = DependencyProperty.Register(nameof(Preview), typeof(bool), typeof(SeriesChart),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty EmptyMessageProperty = DependencyProperty.Register(nameof(EmptyMessage), typeof(string), typeof(SeriesChart),
        new FrameworkPropertyMetadata("Sin datos todavía: ejecuta el modelo para ver cómo evoluciona.", FrameworkPropertyMetadataOptions.AffectsRender));

    // Validated for a white surface (lightness band, chroma floor, contrast ≥ 3:1).
    private static readonly Brush LineBrush = Frozen(0x1F, 0x6F, 0xB2);
    private static readonly Brush BandBrush = Frozen(0xEE, 0xF2, 0xF5);
    private static readonly Brush GridBrush = Frozen(0xE5, 0xEB, 0xF0);
    private static readonly Brush AxisBrush = Frozen(0xBD, 0xCD, 0xD8);
    private static readonly Brush HairBrush = Frozen(0x8A, 0x9B, 0xA8);
    private static readonly Brush BorderBrush = Frozen(0xC9, 0xD5, 0xDE);
    private static readonly Brush InkBrush = Frozen(0x17, 0x2B, 0x3A);
    private static readonly Brush MutedBrush = Frozen(0x52, 0x65, 0x75);
    private static readonly Pen LinePen = FrozenPen(LineBrush, 2, round: true);
    private static readonly Pen GridPen = FrozenPen(GridBrush, 1);
    private static readonly Pen AxisPen = FrozenPen(AxisBrush, 1);
    private static readonly Pen HairPen = FrozenPen(HairBrush, 1);
    private static readonly Pen RingPen = FrozenPen(Brushes.White, 2);
    private static readonly Pen BoxPen = FrozenPen(BorderBrush, 1);
    private static readonly Typeface Face = new("Segoe UI");
    private static readonly Typeface StrongFace = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private Rect _plot = Rect.Empty;
    private int? _hover;

    public SeriesChart()
    {
        Focusable = true;
        ClipToBounds = true;
    }

    public RunSeries? Series { get => (RunSeries?)GetValue(SeriesProperty); set => SetValue(SeriesProperty, value); }
    /// <summary>Index of the measure drawn, in <see cref="RunSeries.Measures"/>; -1 draws nothing.</summary>
    public int MeasureIndex { get => (int)GetValue(MeasureIndexProperty); set => SetValue(MeasureIndexProperty, value); }
    /// <summary>End of the warm-up in simulated seconds: shaded from 0.</summary>
    public double WarmUp { get => (double)GetValue(WarmUpProperty); set => SetValue(WarmUpProperty, value); }

    public bool Preview { get => (bool)GetValue(PreviewProperty); set => SetValue(PreviewProperty, value); }
    public string EmptyMessage { get => (string)GetValue(EmptyMessageProperty); set => SetValue(EmptyMessageProperty, value); }

    /// <summary>The interval read out, if any.</summary>
    internal int? Highlighted => _hover;

    protected override void OnRender(DrawingContext dc)
    {
        var bounds = new Rect(0, 0, ActualWidth, ActualHeight);
        dc.DrawRectangle(Brushes.White, null, bounds);
        _plot = Rect.Empty;
        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var series = Series;
        var measure = MeasureIndex;
        if (series is null || measure < 0 || measure >= series.Measures.Count || series.Count == 0)
        {
            if (bounds.Width < 20) return;
            var empty = Text(EmptyMessage, MutedBrush, 12, dpi);
            empty.MaxTextWidth = bounds.Width - 16;
            empty.TextAlignment = TextAlignment.Center;
            dc.DrawText(empty, new Point(8, Math.Max(0, (bounds.Height - empty.Height) / 2)));
            return;
        }

        var percent = series.Measures[measure].Kind == SeriesKind.Utilization;
        var values = series.Values[measure].Select(value => percent ? value * 100 : value).ToArray();
        var finite = values.Where(double.IsFinite).ToArray();
        var low = Math.Min(0, finite.Length > 0 ? finite.Min() : 0);
        var high = finite.Length > 0 ? finite.Max() : 1;
        if (high <= low) high = low + 1;
        var ticks = Ticks(low, high, Preview ? 4 : 5);
        var (yMin, yMax) = (ticks[0], ticks[^1]);
        var step = ticks.Count > 1 ? ticks[1] - ticks[0] : 1;
        var labels = ticks.Select(tick => Text(TickLabel(tick, step) + (percent ? " %" : ""), MutedBrush, 11, dpi)).ToArray();

        const double top = 10, right = 14, bottom = 24;
        var left = labels.Max(label => label.Width) + 10;
        var plot = new Rect(left, top, Math.Max(0, bounds.Width - left - right), Math.Max(0, bounds.Height - top - bottom));
        if (plot.Width < 40 || plot.Height < 40) return;
        _plot = plot;
        var horizon = Preview ? series.End(series.Count - 1) : series.Horizon;
        double X(double time) => plot.Left + time / horizon * plot.Width;
        double Y(double value) => plot.Bottom - (value - yMin) / (yMax - yMin) * plot.Height;
        static double Crisp(double coordinate) => Math.Round(coordinate) + 0.5;

        // Warm-up: shaded, so the transient it leaves out is visible.
        var warmUp = Math.Min(WarmUp, horizon);
        if (warmUp > 0)
        {
            var band = new Rect(plot.Left, plot.Top, X(warmUp) - plot.Left, plot.Height);
            dc.DrawRectangle(BandBrush, null, band);
            var caption = Text("Calentamiento", MutedBrush, 11, dpi);
            if (band.Width >= caption.Width + 12) dc.DrawText(caption, new Point(band.Left + 6, band.Top + 4));
        }

        for (var i = 0; i < ticks.Count; i++)
        {
            var y = Crisp(Y(ticks[i]));
            dc.DrawLine(i == 0 ? AxisPen : GridPen, new Point(plot.Left, y), new Point(plot.Right, y));
            dc.DrawText(labels[i], new Point(left - 8 - labels[i].Width, y - labels[i].Height / 2));
        }

        // Time ticks: as many as fit side by side.
        var lastRight = double.NegativeInfinity;
        foreach (var time in Ticks(0, horizon, target: Math.Clamp((int)(plot.Width / 110), 2, 8)).Where(time => time <= horizon * (1 + 1e-9)))
        {
            var label = Text(Seconds(time) + " s", MutedBrush, 11, dpi);
            var x = X(time) - label.Width / 2;
            x = Math.Clamp(x, 0, bounds.Width - label.Width);
            if (x < lastRight + 12) continue;
            dc.DrawText(label, new Point(x, plot.Bottom + 5));
            lastRight = x + label.Width;
        }

        var middles = Enumerable.Range(0, series.Count).Select(i => X((series.Start(i) + series.End(i)) / 2)).ToArray();
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            var open = false;
            for (var i = 0; i < series.Count; i++)
            {
                if (!double.IsFinite(values[i])) { open = false; continue; }
                var point = new Point(middles[i], Y(values[i]));
                if (!open) { context.BeginFigure(point, isFilled: false, isClosed: false); open = true; }
                else context.LineTo(point, isStroked: true, isSmoothJoin: true);
            }
        }
        geometry.Freeze();
        dc.DrawGeometry(null, LinePen, geometry);
        // A lone point (the first interval of a run, or one between gaps) still shows.
        for (var i = 0; i < series.Count; i++)
            if (double.IsFinite(values[i]) && (i == 0 || !double.IsFinite(values[i - 1])) && (i + 1 >= series.Count || !double.IsFinite(values[i + 1])))
                dc.DrawEllipse(LineBrush, null, new Point(middles[i], Y(values[i])), 2.5, 2.5);

        if (_hover is { } hover && hover < series.Count)
        {
            var x = Crisp(middles[hover]);
            dc.DrawLine(HairPen, new Point(x, plot.Top), new Point(x, plot.Bottom));
            if (double.IsFinite(values[hover])) dc.DrawEllipse(LineBrush, RingPen, new Point(middles[hover], Y(values[hover])), 4, 4);
            var when = Text($"De {Seconds(series.Start(hover))} a {Seconds(series.End(hover))} s", MutedBrush, 11, dpi);
            var what = Text($"{series.Measures[measure].Label}: {Value(values[hover], percent)}", InkBrush, 12, dpi, strong: true);
            var box = new Rect(0, plot.Top + 6, Math.Max(when.Width, what.Width) + 16, when.Height + what.Height + 12);
            box.X = middles[hover] + 12 + box.Width <= plot.Right ? middles[hover] + 12 : Math.Max(plot.Left, middles[hover] - 12 - box.Width);
            dc.DrawRoundedRectangle(Brushes.White, BoxPen, box, 4, 4);
            dc.DrawText(when, new Point(box.X + 8, box.Y + 6));
            dc.DrawText(what, new Point(box.X + 8, box.Y + 6 + when.Height));
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var count = Series?.Count ?? 0;
        var point = e.GetPosition(this);
        Highlight(_plot.IsEmpty ? null : IntervalAt(point.X, _plot.Left, _plot.Width, count, _plot.Contains(point),
            Preview ? count : RunSeries.Intervals));
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        if (!IsKeyboardFocused) Highlight(null);
    }

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
    }

    /// <summary>Left and right move through the intervals, Home and End go to the ends, Escape hides the reading.</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var count = Series?.Count ?? 0;
        if (count == 0) return;
        int? next = e.Key switch
        {
            Key.Left => Math.Max(0, (_hover ?? count) - 1),
            Key.Right => Math.Min(count - 1, (_hover ?? -1) + 1),
            Key.Home => 0,
            Key.End => count - 1,
            Key.Escape => null,
            _ => -1
        };
        if (next == -1) return;
        Highlight(next);
        e.Handled = true;
    }

    /// <summary>The interval under <paramref name="x"/>, or null outside the plot or past the intervals measured so far.</summary>
    internal static int? IntervalAt(double x, double left, double width, int count, bool inside = true, int displayedIntervals = RunSeries.Intervals)
    {
        if (!inside || width <= 0 || count == 0) return null;
        var index = (int)Math.Floor((x - left) / width * displayedIntervals);
        return index < 0 ? null : Math.Min(index, count - 1);
    }

    /// <summary>Round ticks covering [min, max]: steps of 1, 2, 2,5 or 5 times a power of ten.</summary>
    internal static IReadOnlyList<double> Ticks(double min, double max, int target = 5)
    {
        if (!(max > min)) max = min + 1;
        var raw = (max - min) / Math.Max(1, target);
        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        var step = new[] { 1, 2, 2.5, 5, 10 }.Select(factor => factor * magnitude).First(candidate => candidate >= raw * (1 - 1e-12));
        var first = Math.Floor(min / step + 1e-9);
        var last = Math.Ceiling(max / step - 1e-9);
        var ticks = new List<double>();
        for (var k = first; k <= last; k++) ticks.Add(k * step);
        return ticks;
    }

    internal void Highlight(int? interval)
    {
        if (_hover == interval) return;
        _hover = interval;
        InvalidateVisual();
    }

    private static void OnDataChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var chart = (SeriesChart)sender;
        if (chart._hover >= (chart.Series?.Count ?? 0)) chart._hover = null;
    }

    /// <summary>As many decimals as the step needs (0,25 → 2), so every tick reads the same way.</summary>
    internal static string TickLabel(double value, double step)
    {
        var decimals = 0;
        while (decimals < 6 && Math.Abs(step * Math.Pow(10, decimals) - Math.Round(step * Math.Pow(10, decimals))) > 1e-9 * Math.Pow(10, decimals)) decimals++;
        return Math.Round(value, decimals).ToString("N" + decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.CurrentCulture);
    }

    private static string Value(double value, bool percent)
    {
        if (!double.IsFinite(value)) return "—";
        var magnitude = Math.Abs(value);
        var text = value.ToString(magnitude >= 100 ? "N0" : magnitude >= 10 ? "N1" : "N2", CultureInfo.CurrentCulture);
        return percent ? text + " %" : text;
    }

    private static string Seconds(double value) => value.ToString(value >= 1000 ? "N0" : "0.##", CultureInfo.CurrentCulture);

    private FormattedText Text(string text, Brush brush, double size, double dpi, bool strong = false) =>
        new(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, strong ? StrongFace : Face, size, brush, dpi);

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
