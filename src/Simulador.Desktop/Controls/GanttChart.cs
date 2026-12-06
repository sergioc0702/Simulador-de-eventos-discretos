using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Simulador.Application;
using Simulador.Application.Analysis;
using Simulador.Desktop.ViewModels;

namespace Simulador.Desktop.Controls;

public sealed class GanttChart : CourseDrawing, IScrollInfo
{
    private const double RowHeight = 25, Header = 28;
    private double _offset;
    private Rect _plot = Rect.Empty;
    private TimelinePlot? Timeline => Data as TimelinePlot;

    protected override void OnDataChanged()
    {
        base.OnDataChanged();
        _offset = 0;
        ScrollOwner?.InvalidateScrollInfo();
    }

    protected override Size MeasureOverride(Size availableSize) =>
        new(double.IsFinite(availableSize.Width) ? availableSize.Width : 600,
            double.IsFinite(availableSize.Height) ? availableSize.Height : Math.Max(130, ExtentHeight));

    protected override Size ArrangeOverride(Size finalSize)
    {
        ScrollOwner?.InvalidateScrollInfo();
        return finalSize;
    }

    protected override void Draw(DrawingContext context)
    {
        _plot = Rect.Empty;
        if (Timeline is not { Rows.Count: > 0 } timeline) return;
        var left = Math.Min(160, ActualWidth / 3);
        _plot = new(left, Header, ActualWidth - left - 18, ActualHeight - Header - 5);
        var end = timeline.End > 0 ? timeline.End : 1;
        TimeLabels(context, _plot, timeline.End, 2);
        VerticalGrid(context, _plot, end, timeline.WarmUp);
        context.PushClip(new RectangleGeometry(new Rect(0, Header, ActualWidth, _plot.Height)));
        var first = (int)(_offset / RowHeight);
        for (var index = first; index < timeline.Rows.Count; index++)
        {
            var y = Header + index * RowHeight - _offset;
            if (y > _plot.Bottom) break;
            var row = timeline.Rows[index];
            Text(context, row.Id, 7, y + 3, left - 13);
            foreach (var bar in VisibleBars(row.Bars, end, _plot.Width))
            {
                var x = _plot.X + _plot.Width * (bar.Start / end);
                var width = _plot.Width * ((bar.End - bar.Start) / end);
                context.DrawRectangle(SeriesBrush(bar.State.Color), null, new Rect(x, y + 3, Math.Max(1, width), RowHeight - 7));
            }
        }
        context.Pop();
    }

    protected override string? Hint(Point point)
    {
        if (_plot.IsEmpty || Timeline is not { } timeline || point.Y < _plot.Top || point.Y > _plot.Bottom) return null;
        var index = (int)((point.Y - Header + _offset) / RowHeight);
        if (index >= timeline.Rows.Count) return null;
        var row = timeline.Rows[index];
        if (point.X < _plot.Left) return row.Id;
        var time = (point.X - _plot.Left) / _plot.Width * timeline.End;
        var bars = row.Bars;
        var low = 0;
        var high = bars.Count;
        while (low < high)
        {
            var middle = low + (high - low) / 2;
            if (bars[middle].Start <= time) low = middle + 1;
            else high = middle;
        }
        if (low == 0 || time > bars[low - 1].End) return row.Id;
        var bar = bars[low - 1];
        return $"{row.Id} · {bar.State.Label}\n{Number(bar.Start)} a {Number(bar.End)} s · {Number(bar.End - bar.Start)} s";
    }

    /// <summary>Subpixel activity shares a band. The highest share supplies its visible colour.</summary>
    internal static IReadOnlyList<GanttBar> VisibleBars(IReadOnlyList<GanttBar> bars, double end, double width)
    {
        var limit = Math.Clamp((int)width, 1, 2_000);
        if (bars.Count <= 1 || end <= 0) return bars;
        if (bars.Count <= limit && bars.All(bar => (bar.End - bar.Start) / end * width >= 1)) return bars;

        var result = new List<GanttBar>(limit);
        var at = 0;
        Span<double> durations = stackalloc double[6];
        var states = new MachineStateKey?[durations.Length];
        for (var bucket = 0; bucket < limit; bucket++)
        {
            var start = end * (bucket / (double)limit);
            var stop = end * ((bucket + 1d) / limit);
            while (at < bars.Count && bars[at].End <= start) at++;
            if (at == bars.Count) break;
            var last = at;
            durations.Clear();
            for (var i = at; i < bars.Count && bars[i].Start < stop; i++)
            {
                var bar = bars[i];
                var state = (int)bar.State.State;
                durations[state] += Math.Min(bar.End, stop) - Math.Max(bar.Start, start);
                states[state] = bar.State;
                last = i;
            }
            var winner = 0;
            for (var i = 1; i < durations.Length; i++)
                if (durations[i] > durations[winner]) winner = i;
            if (durations[winner] == 0) continue;
            var from = Math.Max(start, bars[at].Start);
            var to = Math.Min(stop, bars[last].End);
            if (result.Count > 0 && result[^1].End == from && result[^1].State == states[winner])
                result[^1] = result[^1] with { End = to };
            else result.Add(new(from, to, states[winner]!));
        }
        return result.AsReadOnly();
    }

    public bool CanHorizontallyScroll { get; set; }
    public bool CanVerticallyScroll { get; set; } = true;
    public double ExtentHeight => (Timeline?.Rows.Count ?? 0) * RowHeight + Header + 5;
    public double ExtentWidth => ActualWidth;
    public double ViewportHeight => ActualHeight;
    public double ViewportWidth => ActualWidth;
    public double HorizontalOffset => 0;
    public double VerticalOffset => _offset;
    public ScrollViewer? ScrollOwner { get; set; }
    public void LineUp() => SetVerticalOffset(_offset - RowHeight);
    public void LineDown() => SetVerticalOffset(_offset + RowHeight);
    public void PageUp() => SetVerticalOffset(_offset - Math.Max(RowHeight, ViewportHeight - Header));
    public void PageDown() => SetVerticalOffset(_offset + Math.Max(RowHeight, ViewportHeight - Header));
    public void MouseWheelUp() => SetVerticalOffset(_offset - 3 * RowHeight);
    public void MouseWheelDown() => SetVerticalOffset(_offset + 3 * RowHeight);
    public void SetVerticalOffset(double offset)
    {
        var position = Math.Clamp(offset, 0, Math.Max(0, ExtentHeight - ViewportHeight));
        if (position == _offset) return;
        _offset = position;
        InvalidateVisual();
        ScrollOwner?.InvalidateScrollInfo();
    }
    public void LineLeft() { }
    public void LineRight() { }
    public void PageLeft() { }
    public void PageRight() { }
    public void MouseWheelLeft() { }
    public void MouseWheelRight() { }
    public void SetHorizontalOffset(double offset) { }
    public Rect MakeVisible(Visual visual, Rect rectangle) => rectangle;
}
