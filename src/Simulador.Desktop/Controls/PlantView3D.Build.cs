using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Shapes;
using Simulador.Application;
using Simulador.Desktop.Rendering;
using Simulador.Model;

namespace Simulador.Desktop.Controls;

public sealed partial class PlantView3D
{
    public static readonly DependencyProperty IsConnectingProperty = DependencyProperty.Register(
        nameof(IsConnecting), typeof(bool), typeof(PlantView3D), new PropertyMetadata(false, MoveToolChanged));
    public bool IsConnecting { get => (bool)GetValue(IsConnectingProperty); set => SetValue(IsConnectingProperty, value); }
    internal event Action<FlowNodeKind, NodePosition, MachinePreset>? AddRequested;
    internal event Action<string?>? EndpointRequested;
    private readonly Image _ghost = new()
    {
        Width = 78, Height = 56, Opacity = .8, IsHitTestVisible = false, Visibility = Visibility.Collapsed,
        HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top
    };
    private readonly Line _guide = new()
    {
        Stroke = Brushes.Teal, StrokeThickness = 2.5, StrokeDashArray = [3, 2],
        Visibility = Visibility.Collapsed, IsHitTestVisible = false
    };
    private string? _routeOrigin;
    private readonly ModelVisual3D _connections = new();

    private void RefreshRoutes() => _connections.Content = AllowEditing && IsConnecting && Project is { } project
        ? SceneModelBuilder.Connections(project) : null;

    private void ResetGesture()
    {
        CancelObjectMove();
        RefreshRoutes();
        _ghost.Visibility = Visibility.Collapsed;
        SetRouteOrigin(null);
        Cursor = AllowEditing && IsConnecting ? Cursors.Cross : null;
    }

    internal void SetRouteOrigin(string? id)
    {
        _routeOrigin = id;
        _guide.Visibility = Visibility.Collapsed;
    }

    internal void ChooseEndpoint(Point point)
    {
        if (IsConnecting && AllowEditing && !_fixturesDirty)
            EndpointRequested?.Invoke(HitElement(point, fixturesOnly: true)?.Id);
    }

    private void PreviewRoute(Point point)
    {
        if (!IsConnecting || !AllowEditing || _routeOrigin is not { } id || Project is not { } project ||
            PlantScene.Volume(project, id) is not { } volume) return;
        var anchor = new Point3D(volume.X, volume.Z + volume.Height / 2, volume.Y);
        if (!_fixtures.TransformToAncestor(_viewport).TryTransform(anchor, out var start)) return;
        _guide.X1 = start.X;
        _guide.Y1 = start.Y;
        _guide.X2 = point.X;
        _guide.Y2 = point.Y;
        _guide.Visibility = Visibility.Visible;
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        _guide.Visibility = Visibility.Collapsed;
    }

    internal NodePosition? Placement(Point screen)
    {
        if (!AllowEditing || IsConnecting ||
            PlantMoveProjection.Intersect(_camera, _viewport.RenderSize, screen, 0) is not { } floor ||
            floor.X < 0 || floor.Y < 0 || floor.X > NodePosition.MaxCoordinate || floor.Y > NodePosition.MaxCoordinate)
            return null;
        return new(PlantCoordinate(floor.X), PlantCoordinate(floor.Y));
    }

    internal NodePosition? NextPlacement()
    {
        // Search visible floor positions outwards from the camera target.
        for (var ring = 0; ring <= 4; ring++)
        for (var x = -ring; x <= ring; x++)
        for (var y = -ring; y <= ring; y++)
        {
            if (Math.Max(Math.Abs(x), Math.Abs(y)) != ring ||
                Placement(new(ActualWidth * (.5 + .1 * x), ActualHeight * (.5 + .1 * y))) is not { } candidate) continue;
            if (Project?.Layout?.Positions.Values.Any(p => Math.Abs(p.X - candidate.X) < 5 &&
                Math.Abs(p.Y - candidate.Y) < 4) != true) return candidate;
        }
        return null;
    }

    internal bool PlaceItem(IDataObject data, Point screen, bool commit)
    {
        _ghost.Visibility = Visibility.Collapsed;
        if (Placement(screen) is not { } point ||
            data.GetData(GraphSurface.NodeDragFormat, false) is not ValueTuple<FlowNodeKind, MachinePreset> entry ||
            !Enum.IsDefined(entry.Item1) || !Enum.IsDefined(entry.Item2)) return false;
        if (commit) AddRequested?.Invoke(entry.Item1, point, entry.Item2);
        else
        {
            _ghost.Source = EquipmentPreview.Get(entry.Item1, entry.Item2);
            if (!_fixtures.TransformToAncestor(_viewport).TryTransform(new(point.X, 0, point.Y), out var pixel)) return false;
            _ghost.RenderTransform = new TranslateTransform(pixel.X - 39, pixel.Y - 46);
            _ghost.Visibility = Visibility.Visible;
        }
        return true;
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        HandlePlacement(e, false);
    }

    protected override void OnDragLeave(DragEventArgs e)
    {
        base.OnDragLeave(e);
        _ghost.Visibility = Visibility.Collapsed;
    }

    protected override void OnDrop(DragEventArgs e)
    {
        base.OnDrop(e);
        HandlePlacement(e, true);
    }

    private void HandlePlacement(DragEventArgs e, bool commit)
    {
        e.Effects = PlaceItem(e.Data, e.GetPosition(_viewport), commit) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }
}
