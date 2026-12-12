using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Simulador.Application;
using Simulador.Application.Analysis;
using Simulador.Desktop.ViewModels;

namespace Simulador.Desktop.Controls;

internal static class PlantIndicators
{
    private static readonly Typeface Normal = new("Segoe UI");
    private static readonly Typeface Bold = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly Brush Ink = Frozen("#182F26"), Muted = Frozen("#496458"), Green = Frozen("#21654B");
    private static readonly Pen Edge = new(Green, 1);
    private static readonly Dictionary<string, Brush> States = MachineStates.Keys.ToDictionary(s => s.Color, s => Frozen(s.Color));

    static PlantIndicators() => Edge.Freeze();

    private static Brush Frozen(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }

    internal static void Draw(DrawingContext dc, Visual view, Rect area, IReadOnlyList<IndicatorCard> cards,
        Func<string, Point?> anchor)
    {
        if (area.Width < 170 || area.Height < 100) return;
        var used = new List<Rect>();
        var dpi = VisualTreeHelper.GetDpi(view).PixelsPerDip;
        const double width = 164, height = 72;
        foreach (var card in cards)
        {
            if (anchor(card.Id) is not { } at || !area.Contains(at)) continue;
            var x = Math.Clamp(at.X - width / 2, area.Left + 2, area.Right - width - 2);
            var above = new Rect(x, at.Y - height - 27, width, height);
            var below = new Rect(x, at.Y + 58, width, height);
            var left = new Rect(at.X - width - 38, at.Y - height / 2, width, height);
            var right = new Rect(at.X + 38, at.Y - height / 2, width, height);
            var box = new[] { above, below, right, left }.FirstOrDefault(r => area.Contains(r) && !used.Any(item => item.IntersectsWith(r)));
            if (box.Width == 0) continue;
            used.Add(box);
            var edge = new Point(Math.Clamp(at.X, box.Left + 4, box.Right - 4), Math.Clamp(at.Y, box.Top, box.Bottom));
            dc.DrawLine(Edge, edge, at);
            dc.DrawEllipse(Green, null, at, 2.5, 2.5);
            dc.DrawRoundedRectangle(Brushes.White, Edge, box, 6, 6);
            void Line(string value, double top, int size, Brush brush, bool bold)
            {
                var label = new FormattedText(value, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                    bold ? Bold : Normal, size, brush, dpi)
                { MaxTextWidth = width - 18, MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis };
                dc.DrawText(label, new Point(box.Left + 9, box.Top + top));
            }
            Line(card.Pinned ? "●  " + card.Id : card.Id, 4, 11, Green, true);
            Line(card.Primary, 19, 14, Ink, true);
            Line(card.Secondary, 39, 11, Muted, false);
            var start = box.Left + 9;
            var span = width - 18;
            if (card.Data is { States.Count: > 0 } machine)
            {
                foreach (var state in machine.States)
                {
                    var length = span * state.Fraction;
                    dc.DrawRectangle(States[state.Key.Color], null, new Rect(start, box.Top + 59, length, 6));
                    start += length;
                }
            }
            else if (card.Data is { } reading && double.IsFinite(reading.Window.Utilization))
            {
                dc.DrawRectangle(Brushes.Gainsboro, null, new Rect(start, box.Top + 59, span, 6));
                dc.DrawRectangle(Green, null, new Rect(start, box.Top + 59, span * Math.Clamp(reading.Window.Utilization, 0, 1), 6));
            }
            else if (card.Data is { } measured) Line($"{measured.Seconds:G5} s medidos", 54, 10, Muted, false);
        }
    }
}

public sealed partial class GraphSurface
{
    public static readonly DependencyProperty IndicatorsProperty = DependencyProperty.Register(nameof(Indicators),
        typeof(IReadOnlyList<IndicatorCard>), typeof(GraphSurface), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public IReadOnlyList<IndicatorCard>? Indicators
    {
        get => (IReadOnlyList<IndicatorCard>?)GetValue(IndicatorsProperty);
        set => SetValue(IndicatorsProperty, value);
    }

    private void DrawIndicators(DrawingContext dc)
    {
        if (Indicators is not { Count: > 0 } cards) return;
        Point? Anchor(string id)
        {
            if (!nodes.ContainsKey(id)) return null;
            var rect = Screen(Footprint(id));
            return new Point(rect.X + rect.Width / 2, rect.Top);
        }
        PlantIndicators.Draw(dc, this, new Rect(24, 24, Math.Max(0, ActualWidth - 26), Math.Max(0, ActualHeight - 26)), cards, Anchor);
    }
}

public sealed partial class PlantView3D
{
    public static readonly DependencyProperty IndicatorsProperty = DependencyProperty.Register(nameof(Indicators),
        typeof(IReadOnlyList<IndicatorCard>), typeof(PlantView3D), new PropertyMetadata(null,
            (d, _) => ((PlantView3D)d)._indicatorLayer.InvalidateVisual()));
    public IReadOnlyList<IndicatorCard>? Indicators
    {
        get => (IReadOnlyList<IndicatorCard>?)GetValue(IndicatorsProperty);
        set => SetValue(IndicatorsProperty, value);
    }
    private readonly IndicatorLayer _indicatorLayer;

    private sealed class IndicatorLayer(PlantView3D plant) : FrameworkElement
    {
        protected override void OnRender(DrawingContext dc)
        {
            if (plant.Project is not { } project || plant.Indicators is not { Count: > 0 } cards || ActualWidth <= 0) return;
            var projection = plant._fixtures.TransformToAncestor(plant._viewport);
            Point? Anchor(string id)
            {
                if (PlantScene.Volume(project, id) is not { } volume) return null;
                var point = new Point3D(volume.X, volume.Z + volume.Height, volume.Y);
                return Vector3D.DotProduct(point - plant._camera.Position, plant._camera.LookDirection) > 0 &&
                    projection.TryTransform(point, out var pixel) ? pixel : null;
            }
            PlantIndicators.Draw(dc, this, new Rect(RenderSize), cards, Anchor);
        }
    }
}
