using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using Simulador.Application;
using Simulador.Desktop.Rendering;
using Simulador.Engine;
using Simulador.Model;

namespace Simulador.Desktop.Controls;

/// <summary>
/// The plant in 3D, from the same project, state and motion as the plan. The left button orbits or moves
/// a fixture with the move tool, the right or middle button pans and the wheel zooms.
/// </summary>
public sealed partial class PlantView3D : Grid
{
    public static readonly DependencyProperty ProjectProperty = DependencyProperty.Register(nameof(Project), typeof(SimulationProject), typeof(PlantView3D), new PropertyMetadata(null, ProjectChanged));
    public static readonly DependencyProperty SnapshotProperty = DependencyProperty.Register(nameof(Snapshot), typeof(NetworkSnapshot), typeof(PlantView3D), new PropertyMetadata(null, StateChanged));
    public static readonly DependencyProperty MotionProperty = DependencyProperty.Register(nameof(Motion), typeof(PlantMotion), typeof(PlantView3D), new PropertyMetadata(null, StateChanged));
    public static readonly DependencyProperty SelectedNodeIdProperty = DependencyProperty.Register(nameof(SelectedNodeId), typeof(string), typeof(PlantView3D), new PropertyMetadata(null, SelectionChanged));
    public SimulationProject? Project { get => (SimulationProject?)GetValue(ProjectProperty); set => SetValue(ProjectProperty, value); }
    public NetworkSnapshot? Snapshot { get => (NetworkSnapshot?)GetValue(SnapshotProperty); set => SetValue(SnapshotProperty, value); }
    public PlantMotion? Motion { get => (PlantMotion?)GetValue(MotionProperty); set => SetValue(MotionProperty, value); }
    public string? SelectedNodeId { get => (string?)GetValue(SelectedNodeIdProperty); set => SetValue(SelectedNodeIdProperty, value); }
    /// <summary>The element clicked (null: the floor), whether Ctrl was held, and false; as on the plan.</summary>
    public Func<string?, bool, bool, bool>? SelectionRequest { get; set; }

    private const double DefaultYaw = -20, DefaultPitch = 42;
    private readonly Viewport3D _viewport = new() { ClipToBounds = true, IsHitTestVisible = false };
    private readonly PerspectiveCamera _camera = new() { FieldOfView = 45, UpDirection = new Vector3D(0, 1, 0) };
    private readonly ModelVisual3D _floor = new(), _fixtures = new(), _contents = new(), _selection = new(), _route = new();
    private readonly Border _card;
    private readonly TextBlock _cardName = new() { FontWeight = FontWeights.SemiBold, FontSize = 13, Foreground = Ink() };
    private readonly TextBlock _cardStatus = new() { FontSize = 11, Foreground = Muted(), TextWrapping = TextWrapping.Wrap, MaxWidth = 300 };
    private readonly SceneModelBuilder _detailed = new(ModelCatalog.Default), _overview = new();
    internal bool UsingOverview { get; private set; }
    private SceneModelBuilder _builder => UsingOverview ? _overview : _detailed;
    private readonly SceneHeadings _headings = new();
    private SceneModel? _fixtureModel, _contentModel;
    private SceneModel? _contentFixtures;
    private bool _drawnDuringRun;
    private WorkMotion[] _drawnHandlers = [];
    private IReadOnlyList<SceneObject>? _drawnObjects;
    private IReadOnlyDictionary<int, Brush> _partBrushes = new Dictionary<int, Brush>();
    private Rect _floorArea = Rect.Empty;
    private Point3D _target = new(10, 0.5, 6);
    private double _distance = 40, _yaw = DefaultYaw, _pitch = DefaultPitch, _lastTime = double.NaN;
    private Point _pressed, _last;
    private MouseButton? _dragging;
    private bool _moved, _fixturesDirty = true, _contentsPending, _fitted;

    /// <summary>How long the last builds took and how many things the run put on the plant, for measuring large plants.</summary>
    public (TimeSpan Fixtures, TimeSpan Contents, int Things) LastBuild { get; private set; }

    public PlantView3D()
    {
        Background = new SolidColorBrush(ScenePalette.Surround);
        Focusable = true;
        FocusVisualStyle = null;
        ClipToBounds = true;
        // The grid handles input and HitElement performs explicit mesh picking.
        _viewport.Camera = _camera;
        Loaded += (_, _) => UpdateQuality();
        var lights = EquipmentPreview.Lights();
        _viewport.Children.Add(new ModelVisual3D { Content = lights });
        foreach (var layer in new[] { _floor, _fixtures, _contents, _selection, _route, _connections }) _viewport.Children.Add(layer);
        Children.Add(_viewport);
        AllowDrop = true;
        Children.Add(_guide);
        Children.Add(_ghost);
        var text = new StackPanel();
        text.Children.Add(_cardName);
        text.Children.Add(_cardStatus);
        _card = new Border
        {
            Child = text, Background = new SolidColorBrush(Color.FromArgb(0xF2, 0xFF, 0xFF, 0xFF)), BorderBrush = new SolidColorBrush(Color.FromRgb(0xD9, 0xE2, 0xE8)),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(10, 7, 10, 8), Margin = new Thickness(12),
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false, Visibility = Visibility.Collapsed
        };
        Children.Add(_card);
        _indicatorLayer = new IndicatorLayer(this) { IsHitTestVisible = false };
        Children.Add(_indicatorLayer);
        System.Windows.Automation.AutomationProperties.SetName(this, "Vista 3D de la planta");
        _selection.Transform = _previewOffset;
        _restoreDetail.Tick += (_, _) => RestoreDetail();
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible) Refresh();
            else { RestoreDetail(); CancelObjectMove(); }
        };
        UpdateCamera();
    }

    /// <summary>The whole plant from the front and above, a little from the left, as close as it fits.</summary>
    public void FitToContent() => FitTo(Project is null ? new SceneBounds(0, 0, 20, 12) : PlantScene.Bounds(Project));

    internal void FocusElement(string id, bool keepZoom = false)
    {
        if (Project is not { } project || PlantScene.Volume(project, id) is not { } volume) return;
        CancelObjectMove();
        volume = _builder.AdjustVolume(volume);
        _target = new Point3D(volume.X, volume.Z + volume.Height / 2, volume.Y);
        if (!keepZoom)
        {
            var extent = Math.Max(volume.Width, Math.Max(volume.Depth, volume.Height));
            var aspect = ActualHeight > 0 ? Math.Max(0.3, Math.Min(1, ActualWidth / ActualHeight)) : 1;
            _distance = Math.Clamp(_distance, Math.Min(5000, 1.5 * extent / aspect), Math.Min(5000, Math.Max(14, 3 * extent / aspect)));
        }
        _fitted = true;
        UpdateCamera();
    }

    /// <summary>A part of the plan (metres) seen from the front and above, as close as it fits.</summary>
    public void FitTo(SceneBounds bounds)
    {
        CancelObjectMove();
        _target = new Point3D(bounds.CentreX, 0, bounds.CentreY);
        (_yaw, _pitch) = (DefaultYaw, DefaultPitch);
        var (yaw, pitch) = (_yaw * Math.PI / 180, _pitch * Math.PI / 180);
        var towards = new Vector3D(Math.Cos(pitch) * Math.Sin(yaw), Math.Sin(pitch), Math.Cos(pitch) * Math.Cos(yaw));
        var right = new Vector3D(Math.Cos(yaw), 0, -Math.Sin(yaw));
        var up = Vector3D.CrossProduct(right, -towards);
        var aspect = ActualWidth > 0 && ActualHeight > 0 ? ActualWidth / ActualHeight : 1.6;
        var across = Math.Tan(_camera.FieldOfView * Math.PI / 360) / 1.06;
        var high = across / aspect;
        // Include the overhead beam and the lift roof when fitting tall stations.
        var top = Project?.Network.Nodes.Any(n => n is ProcessorNodeDefinition { IsHandlingStation: true }) == true ? 3.3 : 2;
        _distance = 4;
        foreach (var x in new[] { bounds.MinX, bounds.MaxX })
            foreach (var z in new[] { bounds.MinY, bounds.MaxY })
                foreach (var height in new[] { 0d, top })
                {
                    var corner = new Point3D(x, height, z) - _target;
                    var depth = Vector3D.DotProduct(corner, towards);
                    _distance = Math.Max(_distance, Math.Max(Math.Abs(Vector3D.DotProduct(corner, right)) / across, Math.Abs(Vector3D.DotProduct(corner, up)) / high) + depth);
                }
        _distance = Math.Min(_distance, 5000);
        _fitted = true;
        UpdateCamera();
    }

    /// <summary>Builds everything now instead of at the next refresh; used by captures and measurements.</summary>
    public void RebuildNow()
    {
        _builder.ClearFixtures();
        RebuildFixtures();
        RebuildContents();
        UpdateSelection();
    }

    private static void ProjectChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var view = (PlantView3D)d;
        view.CancelObjectMove();
        view.RestoreDetail();
        view._overview.ClearFixtures();
        view._fixturesDirty = true;
        view._indicatorLayer.InvalidateVisual();
        // An add and its property edit can publish two projects before WPF draws the next frame.
        view.ScheduleContents();
    }

    private static void StateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var view = (PlantView3D)d;
        if (e.Property == MotionProperty)
        {
            if (e.NewValue != null) view.Moving();
            else view.RestoreDetail();
        }
        view.ScheduleContents();
    }

    private static void SelectionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var view = (PlantView3D)d;
        if (view._objectMove is { } move && view.SelectedNodeId != move.Id) view.CancelObjectMove();
        if (view.IsVisible) view.UpdateSelection();
    }

    private readonly DispatcherTimer _restoreDetail = new() { Interval = TimeSpan.FromMilliseconds(220) };
    private readonly BitmapCache _draft = new(.6);
    private bool _limitedGraphics;

    private void RestoreDetail()
    {
        _restoreDetail.Stop();
        _viewport.CacheMode = null;
        SetOverview(false);
    }

    private void SetOverview(bool enabled)
    {
        if (UsingOverview == enabled) return;
        UsingOverview = enabled;
        _fixturesDirty = true;
        ScheduleContents();
    }

    private void Moving()
    {
        if (!_limitedGraphics || !IsVisible || _objectMove != null) return;
        // Preserve full equipment detail when inspecting a station up close.
        if (Project is not { } project || project.Network.Nodes.Count < 20 || _distance < 35)
        {
            if (_viewport.CacheMode != null) RestoreDetail();
            return;
        }
        _viewport.CacheMode ??= _draft;
        SetOverview(project.Network.Nodes.Count >= 50);
        _restoreDetail.Stop();
        _restoreDetail.Start();
    }

    private void UpdateQuality()
    {
        _limitedGraphics = (RenderCapability.Tier >> 16) <= 1 ||
            RenderOptions.ProcessRenderMode == System.Windows.Interop.RenderMode.SoftwareOnly ||
            (PresentationSource.FromVisual(this) as System.Windows.Interop.HwndSource)?.CompositionTarget?.RenderMode
                == System.Windows.Interop.RenderMode.SoftwareOnly;
        if (!_limitedGraphics) RestoreDetail();
    }

    private void Refresh()
    {
        UpdateQuality();
        if (_fixturesDirty) RebuildFixtures();
        ScheduleContents();
        UpdateSelection();
        if (!_fitted) Dispatcher.BeginInvoke(FitToContent, DispatcherPriority.Loaded);
    }

    private void RebuildFixtures()
    {
        _fixturesDirty = false;
        RefreshRoutes();
        if (Project is not { } project)
        {
            _builder.ClearFixtures();
            _fixtures.Content = null;
            _fixtureModel = null;
            return;
        }
        var clock = Stopwatch.StartNew();
        var model = _builder.Fixtures(project);
        if (!ReferenceEquals(model, _fixtureModel))
        {
            _fixtureModel = model;
            _fixtures.Content = model.Model;
        }
        _partBrushes = PartColors.From(project.Network.Types);
        var bounds = PlantScene.Bounds(project);
        var area = new Rect(new Point(Math.Floor((bounds.MinX - 10) / 5) * 5, Math.Floor((bounds.MinY - 10) / 5) * 5),
            new Point(Math.Ceiling((bounds.MaxX + 10) / 5) * 5, Math.Ceiling((bounds.MaxY + 10) / 5) * 5));
        if (area != _floorArea)
        {
            _floorArea = area;
            _floor.Content = SceneModelBuilder.Floor(area.Left, area.Top, area.Right, area.Bottom);
        }
        LastBuild = (clock.Elapsed, LastBuild.Contents, LastBuild.Things);
    }

    private void ScheduleContents()
    {
        if (_contentsPending || !IsVisible) return;
        _contentsPending = true;
        Dispatcher.BeginInvoke(() => { if (_contentsPending) RebuildContents(); }, DispatcherPriority.Render);
    }

    private void RebuildContents()
    {
        _contentsPending = false;
        var fixturesChanged = _fixturesDirty;
        if (fixturesChanged) RebuildFixtures();
        if (Project is not { } project)
        {
            _contents.Content = null;
            _contentModel = null;
            _contentFixtures = null;
            _drawnObjects = null;
            _drawnHandlers = [];
            UpdateSelection();
            return;
        }
        var time = Snapshot?.Time ?? double.NaN;
        // A new run (or none): vehicles and operators start facing along x again.
        if (!(time >= _lastTime)) _headings.Clear();
        _lastTime = time;
        var clock = Stopwatch.StartNew();
        var things = PlantScene.Contents(project, Snapshot, Snapshot is null ? null : Motion, _headings);
        // Ordinary processor progress affects the card, not its mesh. Handling arms also move.
        var running = Snapshot != null;
        var handlers = _builder.HandlerMotion(running ? Motion?.Work : null);
        if (_drawnObjects == null || running != _drawnDuringRun || (running && fixturesChanged)
            || !ReferenceEquals(_contentFixtures, _fixtureModel)
            || !handlers.AsSpan().SequenceEqual(_drawnHandlers) || !things.SequenceEqual(_drawnObjects))
        {
            _contentModel = _builder.Contents(things, _partBrushes, handlers);
            _contents.Content = _contentModel.Model;
            _drawnObjects = things;
            _contentFixtures = _fixtureModel;
            _drawnDuringRun = running;
            _drawnHandlers = handlers;
        }
        LastBuild = (LastBuild.Fixtures, clock.Elapsed, things.Count);
        if (fixturesChanged) UpdateSelection();
        else UpdateCard();
    }

    internal void HighlightConnection((string From, string To)? route)
    {
        _route.Content = Project is { } project && route is { } link
            ? SceneModelBuilder.Route(project, link.From, link.To) : null;
    }

    private SceneObject? _selectionVolume;

    private void UpdateSelection()
    {
        var volume = Project is { } project && SelectedNodeId is { } id ? PlantScene.Volume(project, id) : null;
        if (_selectionVolume != volume)
        {
            _selectionVolume = volume;
            _selection.Content = volume is { } box ? SceneModelBuilder.Selection(box) : null;
        }
        UpdateCard();
    }

    /// <summary>Name, kind and what it is doing, in the same words as the plan.</summary>
    private void UpdateCard()
    {
        var node = Project?.Network.Nodes.FirstOrDefault(item => item.Id == SelectedNodeId);
        if (node is null) { _card.Visibility = Visibility.Collapsed; return; }
        var kind = NodeKinds.Of(node);
        var state = Snapshot?.Nodes.FirstOrDefault(item => item.Id == node.Id);
        var work = node is ProcessorNodeDefinition { IsHandlingStation: true }
            ? Motion?.Work.FirstOrDefault(item => item.NodeId == node.Id) : null;
        _cardName.Text = node.Id;
        _cardStatus.Text = _objectMove?.Destination is { } at
            ? $"Destino · X {at.X:0.##} m · Y {at.Y:0.##} m"
            : $"{MachineCatalog.Name(node)} · {GraphSurface.Status(node, kind, state is { Id: not null } found ? found : null, work)}";
        _card.Visibility = Visibility.Visible;
    }

    private void UpdateCamera()
    {
        var (yaw, pitch) = (_yaw * Math.PI / 180, _pitch * Math.PI / 180);
        var offset = new Vector3D(Math.Cos(pitch) * Math.Sin(yaw), Math.Sin(pitch), Math.Cos(pitch) * Math.Cos(yaw)) * _distance;
        _indicatorLayer.InvalidateVisual();
        _guide.Visibility = Visibility.Collapsed;
        Moving();
        _camera.Position = _target + offset;
        _camera.LookDirection = -offset;
        _camera.NearPlaneDistance = Math.Max(0.05, _distance * 0.01);
        _camera.FarPlaneDistance = _distance * 10 + 500;
    }

    internal void Orbit(double yaw, double pitch)
    {
        _yaw = (_yaw + yaw) % 360;
        _pitch = Math.Clamp(_pitch + pitch, 8, 89);
        UpdateCamera();
    }

    private void Zoom(double factor)
    {
        _distance = Math.Clamp(_distance * factor, 1.5, 5000);
        UpdateCamera();
    }

    /// <summary>Moves the point looked at along the floor, so the plant follows the pointer.</summary>
    private void Pan(Vector drag)
    {
        var yaw = _yaw * Math.PI / 180;
        var right = new Vector3D(Math.Cos(yaw), 0, -Math.Sin(yaw));
        var forward = new Vector3D(-Math.Sin(yaw), 0, -Math.Cos(yaw));
        var metres = 2 * _distance * Math.Tan(_camera.FieldOfView * Math.PI / 360) / Math.Max(1, ActualWidth);
        _target += (-drag.X * right + drag.Y * forward / Math.Max(0.35, Math.Sin(_pitch * Math.PI / 180))) * metres;
        UpdateCamera();
    }

    internal event Action<string>? InspectRequested;

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (_dragging is not null) return;
        if (!IsConnecting && e.ClickCount == 2 && e.ChangedButton == MouseButton.Left && Keyboard.Modifiers == ModifierKeys.None &&
            HitElement(e.GetPosition(_viewport))?.Id is { } id && InspectRequested != null)
        {
            InspectRequested(id);
            e.Handled = true;
            return;
        }
        _pressed = _last = e.GetPosition(this);
        if (e.ChangedButton == MouseButton.Left && !Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
            TryStartObjectMove(e.GetPosition(_viewport));
        _dragging = e.ChangedButton;
        _moved = false;
        CaptureMouse();
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragging is not { } button)
        {
            PreviewRoute(e.GetPosition(_viewport));
            return;
        }
        _guide.Visibility = Visibility.Collapsed;
        if (_objectMove is not null)
        {
            PreviewObjectMove(e.GetPosition(_viewport));
            return;
        }
        var point = e.GetPosition(this);
        var drag = point - _last;
        _last = point;
        if ((point - _pressed).Length > 4) _moved = true;
        if (!_moved) return;
        if (button == MouseButton.Left) Orbit(-drag.X * 0.4, drag.Y * 0.3);
        else Pan(drag);
    }

    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        base.OnMouseUp(e);
        if (_dragging != e.ChangedButton) return;
        if (_objectMove is not null)
        {
            FinishObjectMove(e.GetPosition(_viewport));
            e.Handled = true;
            return;
        }
        _dragging = null;
        ReleaseMouseCapture();
        if (!_moved && e.ChangedButton == MouseButton.Left)
        {
            var point = e.GetPosition(_viewport);
            if (IsConnecting) ChooseEndpoint(point);
            else SelectionRequest?.Invoke(HitElement(point)?.Id, Keyboard.Modifiers.HasFlag(ModifierKeys.Control), false);
        }
        e.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        CancelObjectMove();
        _dragging = null;
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        if (_objectMove is null) Zoom(Math.Pow(0.88, e.Delta / 120.0));
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_objectMove is not null)
        {
            if (e.Key == Key.Escape) CancelObjectMove();
            if (e.Key is Key.Escape or Key.Left or Key.Right or Key.Up or Key.Down or Key.Add or Key.OemPlus or Key.Subtract or Key.OemMinus)
                e.Handled = true;
            return;
        }
        switch (e.Key)
        {
            case Key.Left: Orbit(5, 0); break;
            case Key.Right: Orbit(-5, 0); break;
            case Key.Up: Orbit(0, 4); break;
            case Key.Down: Orbit(0, -4); break;
            case Key.Add or Key.OemPlus: Zoom(0.85); break;
            case Key.Subtract or Key.OemMinus: Zoom(1 / 0.85); break;
            default: return;
        }
        e.Handled = true;
    }

    /// <summary>The element of the nearest thing under the point; null over the floor, an aisle or nothing.</summary>
    private (string Id, double Height)? HitElement(Point point, bool fixturesOnly = false)
    {
        (string Id, double Height)? element = null;
        VisualTreeHelper.HitTest(_viewport, null, result =>
        {
            if (result is RayMeshGeometry3DHitTestResult hit && hit.ModelHit is GeometryModel3D model)
            {
                var scene = hit.VisualHit == _fixtures ? _fixtureModel : !fixturesOnly && hit.VisualHit == _contents ? _contentModel : null;
                if (scene?.Owner(model, hit.VertexIndex1) is { } id)
                {
                    element = (id, hit.PointHit.Y);
                    return HitTestResultBehavior.Stop;
                }
            }
            return HitTestResultBehavior.Continue;
        }, new PointHitTestParameters(point));
        return element;
    }

    private static Brush Ink() => new SolidColorBrush(Color.FromRgb(0x17, 0x2B, 0x3A));
    private static Brush Muted() => new SolidColorBrush(Color.FromRgb(0x52, 0x65, 0x75));
}
