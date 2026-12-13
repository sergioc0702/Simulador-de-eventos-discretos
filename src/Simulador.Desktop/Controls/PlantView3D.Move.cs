using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using Simulador.Application;
using Simulador.Desktop.Rendering;

namespace Simulador.Desktop.Controls;

public sealed partial class PlantView3D
{
    public static readonly DependencyProperty AllowEditingProperty = DependencyProperty.Register(
        nameof(AllowEditing), typeof(bool), typeof(PlantView3D), new PropertyMetadata(false, MoveToolChanged));
    public static readonly DependencyProperty IsMoveToolActiveProperty = DependencyProperty.Register(
        nameof(IsMoveToolActive), typeof(bool), typeof(PlantView3D), new PropertyMetadata(false, MoveToolChanged));
    public static readonly DependencyProperty SnapToGridProperty = DependencyProperty.Register(
        nameof(SnapToGrid), typeof(bool), typeof(PlantView3D), new PropertyMetadata(true));

    public bool AllowEditing { get => (bool)GetValue(AllowEditingProperty); set => SetValue(AllowEditingProperty, value); }
    public bool IsMoveToolActive { get => (bool)GetValue(IsMoveToolActiveProperty); set => SetValue(IsMoveToolActiveProperty, value); }
    public bool SnapToGrid { get => (bool)GetValue(SnapToGridProperty); set => SetValue(SnapToGridProperty, value); }
    public event Action<string, NodePosition>? MoveRequested;

    private sealed record ObjectMove(string Id, NodePosition Origin, Point Pressed, NodePosition Anchor, double Height)
    {
        internal NodePosition? Destination { get; set; }
    }

    private ObjectMove? _objectMove;
    private readonly TranslateTransform3D _previewOffset = new();

    private static void MoveToolChanged(DependencyObject target, DependencyPropertyChangedEventArgs e) =>
        ((PlantView3D)target).ResetGesture();

    internal bool TryStartObjectMove(Point screen)
    {
        if (!AllowEditing || IsConnecting || !IsMoveToolActive || _fixturesDirty || HitElement(screen, fixturesOnly: true) is not { } hit ||
            Project?.Layout?.Positions.ContainsKey(hit.Id) != true ||
            PlantMoveProjection.Intersect(_camera, _viewport.RenderSize, screen, hit.Height) is not { } anchor)
            return false;
        if (SelectionRequest?.Invoke(hit.Id, false, false) == false ||
            Project?.Layout?.Positions.TryGetValue(hit.Id, out var origin) != true)
            return false;

        _objectMove = new(hit.Id, origin, screen, anchor, hit.Height);
        Cursor = Cursors.SizeAll;
        return true;
    }

    internal void PreviewObjectMove(Point screen)
    {
        if (_objectMove is not { } move) return;
        NodePosition? destination = null;
        if ((screen - move.Pressed).Length > 4 &&
            PlantMoveProjection.Intersect(_camera, _viewport.RenderSize, screen, move.Height) is { } target)
        {
            destination = new(PlantCoordinate(move.Origin.X + (target.X - move.Anchor.X)),
                PlantCoordinate(move.Origin.Y + (target.Y - move.Anchor.Y)));
        }

        if (move.Destination == destination) return;
        move.Destination = destination;
        _previewOffset.OffsetX = (destination?.X ?? move.Origin.X) - move.Origin.X;
        _previewOffset.OffsetZ = (destination?.Y ?? move.Origin.Y) - move.Origin.Y;
        UpdateCard();
    }

    private double PlantCoordinate(double value) =>
        Math.Clamp(SnapToGrid ? PlantGeometry.Snap(value) : Math.Round(value, 9), 0, NodePosition.MaxCoordinate);

    internal void FinishObjectMove(Point screen)
    {
        if (_objectMove is not { } move) return;
        PreviewObjectMove(screen);
        CancelObjectMove();
        if (AllowEditing && IsMoveToolActive && move.Destination is { } destination && destination != move.Origin)
            MoveRequested?.Invoke(move.Id, destination);
    }

    internal bool CancelObjectMove()
    {
        if (_objectMove is null) return false;
        _objectMove = null;
        _dragging = null;
        _previewOffset.OffsetX = _previewOffset.OffsetZ = 0;
        Cursor = null;
        if (IsMouseCaptured) ReleaseMouseCapture();
        UpdateCard();
        return true;
    }
}
