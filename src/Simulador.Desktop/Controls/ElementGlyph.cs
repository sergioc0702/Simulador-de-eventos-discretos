using System.Windows;
using System.Windows.Media;
using Simulador.Model;

namespace Simulador.Desktop.Controls;

/// <summary>The element's symbol, drawn exactly as on the plant, for lists and buttons.</summary>
public sealed class ElementGlyph : FrameworkElement
{
    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(nameof(Kind), typeof(FlowNodeKind), typeof(ElementGlyph),
        new FrameworkPropertyMetadata(FlowNodeKind.Source, FrameworkPropertyMetadataOptions.AffectsRender));
    public FlowNodeKind Kind { get => (FlowNodeKind)GetValue(KindProperty); set => SetValue(KindProperty, value); }

    public ElementGlyph() { Width = 18; Height = 18; IsHitTestVisible = false; SnapsToDevicePixels = true; }

    protected override void OnRender(DrawingContext dc) =>
        GraphSurface.DrawGlyph(dc, Kind, new Point(ActualWidth / 2, ActualHeight / 2), Math.Min(ActualWidth, ActualHeight));
}
