using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Simulador.Application.Analysis;

namespace Simulador.Desktop.Controls;

/// <summary>Drawing and pointer inspection shared by the course charts.</summary>
public abstract class CourseDrawing : FrameworkElement
{
    public static readonly DependencyProperty DataProperty = DependencyProperty.Register(nameof(Data), typeof(object),
        typeof(CourseDrawing), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender,
            (view, _) => ((CourseDrawing)view).OnDataChanged()));
    private static readonly Typeface Face = new("Segoe UI");
    private static readonly Brush Ink = ColorBrush("#172B3A");
    private static readonly Brush Muted = ColorBrush("#526575");
    private static readonly Brush Warm = ColorBrush("#EEF2F5");
    private static readonly Pen Grid = Stroke("#E5EBF0", 1);
    private readonly Dictionary<string, Brush> _brushes = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<(Rect Area, string Text)> _hits = [];

    protected CourseDrawing() => ClipToBounds = true;

    public object? Data { get => GetValue(DataProperty); set => SetValue(DataProperty, value); }

    protected virtual void OnDataChanged() => ToolTip = null;
    protected sealed override void OnRender(DrawingContext context)
    {
        _hits.Clear();
        context.DrawRectangle(Brushes.White, null, new Rect(RenderSize));
        if (ActualWidth > 80 && ActualHeight > 52) Draw(context);
    }
    protected abstract void Draw(DrawingContext context);

    protected Brush SeriesBrush(string color)
    {
        if (!_brushes.TryGetValue(color, out var brush)) _brushes[color] = brush = ColorBrush(color);
        return brush;
    }

    protected static Pen Stroke(string color, double width)
    {
        var pen = new Pen(ColorBrush(color), width);
        pen.Freeze();
        return pen;
    }

    private static Brush ColorBrush(string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }

    protected static string Number(double value) => ResultPresentation.Number(value, CultureInfo.CurrentCulture);

    protected void Text(DrawingContext context, string value, double x, double y, double width, bool muted = false,
        TextAlignment alignment = TextAlignment.Left)
    {
        if (width < 1) return;
        var text = new FormattedText(value, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Face, 12,
            muted ? Muted : Ink, VisualTreeHelper.GetDpi(this).PixelsPerDip)
        { MaxTextWidth = width, MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis, TextAlignment = alignment };
        context.DrawText(text, new(x, y));
    }

    protected void VerticalGrid(DrawingContext context, Rect plot, double end, double warmUp)
    {
        if (warmUp > 0)
            context.DrawRectangle(Warm, null, new Rect(plot.X, plot.Y, plot.Width * Math.Min(1, warmUp / end), plot.Height));
        for (var i = 0; i <= 4; i++)
        {
            var x = plot.X + plot.Width * i / 4;
            context.DrawLine(Grid, new(x, plot.Top), new(x, plot.Bottom));
        }
    }

    protected void TimeLabels(DrawingContext context, Rect plot, double end, double y)
    {
        for (var i = 0; i <= 4; i++)
        {
            var x = plot.X + plot.Width * i / 4;
            var start = Math.Clamp(x - 35, 0, ActualWidth - 70);
            Text(context, Number(end * i / 4) + " s", start, y, 70, muted: true, TextAlignment.Center);
        }
    }

    protected void ValueAxis(DrawingContext context, Rect plot, double maximum, string unit)
    {
        Text(context, unit, plot.X, 2, plot.Width, muted: true);
        for (var i = 0; i <= 4; i++)
        {
            var y = plot.Bottom - plot.Height * i / 4;
            context.DrawLine(Grid, new(plot.Left, y), new(plot.Right, y));
            Text(context, Number(maximum * i / 4), 0, y - 9, plot.X - 6, muted: true, TextAlignment.Right);
        }
    }

    protected void Hit(Rect area, string text) => _hits.Add((area, text));
    protected virtual string? Hint(Point point)
    {
        for (var i = _hits.Count - 1; i >= 0; i--)
            if (_hits[i].Area.Contains(point)) return _hits[i].Text;
        return null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hint = Hint(e.GetPosition(this));
        if (!Equals(ToolTip, hint)) ToolTip = hint;
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        ToolTip = null;
    }
}
