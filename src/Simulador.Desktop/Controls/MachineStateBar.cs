using System.Windows;
using System.Windows.Media;
using Simulador.Application;
using Simulador.Application.Analysis;
using Simulador.Desktop.Rendering;

namespace Simulador.Desktop.Controls;

public sealed class MachineStateBar : FrameworkElement
{
    public static readonly DependencyProperty SlicesProperty = DependencyProperty.Register(nameof(Slices),
        typeof(IReadOnlyList<MachineStateSlice>), typeof(MachineStateBar),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    private static readonly IReadOnlyDictionary<MachineLight, Brush> Colors = MachineStates.Keys.ToDictionary(
        key => key.State, key => Frozen(ScenePalette.Light(key.State)));

    public IReadOnlyList<MachineStateSlice>? Slices
    {
        get => (IReadOnlyList<MachineStateSlice>?)GetValue(SlicesProperty);
        set => SetValue(SlicesProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        var left = 0d;
        foreach (var slice in Slices ?? [])
        {
            var width = Math.Min(ActualWidth - left, ActualWidth * slice.Fraction);
            if (width <= 0) continue;
            dc.DrawRectangle(Colors[slice.Key.State], null, new Rect(left, 0, width, ActualHeight));
            left += width;
        }
    }

    private static Brush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
