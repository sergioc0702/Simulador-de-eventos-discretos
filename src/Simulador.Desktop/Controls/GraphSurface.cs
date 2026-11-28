using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Simulador.Application;
using Simulador.Engine;
using Simulador.Model;

namespace Simulador.Desktop.Controls;

/// <summary>A single retained drawing surface: nodes and entities never create controls.</summary>
public sealed class GraphSurface : FrameworkElement
{
    public const string NodeDragFormat = "Simulador.NodeKind";
    public const double NodeWidth = 152, NodeHeight = 84;
    public static readonly DependencyProperty ProjectProperty = DependencyProperty.Register(nameof(Project), typeof(SimulationProject), typeof(GraphSurface), new FrameworkPropertyMetadata(null, Changed));
    public static readonly DependencyProperty SnapshotProperty = DependencyProperty.Register(nameof(Snapshot), typeof(NetworkSnapshot), typeof(GraphSurface), new FrameworkPropertyMetadata(null, Changed));
    public static readonly DependencyProperty SelectedNodeIdProperty = DependencyProperty.Register(nameof(SelectedNodeId), typeof(string), typeof(GraphSurface), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));
    public static readonly DependencyProperty IsConnectingProperty = DependencyProperty.Register(nameof(IsConnecting), typeof(bool), typeof(GraphSurface), new FrameworkPropertyMetadata(false, ConnectingChanged));
    public SimulationProject? Project { get => (SimulationProject?)GetValue(ProjectProperty); set => SetValue(ProjectProperty, value); }
    public NetworkSnapshot? Snapshot { get => (NetworkSnapshot?)GetValue(SnapshotProperty); set => SetValue(SnapshotProperty, value); }
    public string? SelectedNodeId { get => (string?)GetValue(SelectedNodeIdProperty); set => SetValue(SelectedNodeIdProperty, value); }
    public bool IsConnecting { get => (bool)GetValue(IsConnectingProperty); set => SetValue(IsConnectingProperty, value); }
    public Func<string?, bool>? SelectionRequest { get; set; }
    public event Action<FlowNodeKind, NodePosition>? AddRequested;
    public event Action<string, NodePosition>? MoveRequested;
    public event Action<string, string>? ConnectionRequested;
    public event Action<double>? ZoomChanged;
    public event Action<string>? InstructionChanged;

    private static SolidColorBrush Brush(string color) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)); b.Freeze(); return b; }
    private static Pen Stroke(Brush brush, double width) { var p = new Pen(brush, width); p.Freeze(); return p; }
    private static readonly Brush Paper = Brush("#F8FAFC"), Ink = Brush("#172B3A"), Muted = Brush("#526575"), Grid = Brush("#D9E2E8"), Blue = Brush("#176B91"), White = Brushes.White;
    private static readonly Brush[] Roles = [Brush("#126A58"), Brush("#735B19"), Brush("#176B91"), Brush("#654E87")];
    private static readonly Pen Border = Stroke(Brush("#AABAC5"), 1), Link = Stroke(Muted, 1.6), Selection = Stroke(Blue, 2.5), FocusBorder = Stroke(Blue, 1);
    private static readonly Typeface Normal = new("Segoe UI"), Strong = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private readonly Dictionary<string, NodePosition> positions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, NodeSnapshot> states = new(StringComparer.Ordinal);
    private readonly Dictionary<(string, double, bool, bool), FormattedText> texts = new();
    private double zoom = 1;
    private Vector pan = new(48, 64);
    private Point pressed, pointer;
    private Vector originalPan;
    private string? dragging, connectionOrigin;
    private NodePosition originalPosition, preview;
    private bool panning;

    public GraphSurface()
    {
        Focusable = true;
        AllowDrop = true;
        ClipToBounds = true;
        Cursor = Cursors.Arrow;
        AutomationPropertiesName();
    }

    private void AutomationPropertiesName() => System.Windows.Automation.AutomationProperties.SetName(this, "Planta de simulación. Arrastre el fondo para desplazar y use la rueda para acercar.");

    private static void Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var surface = (GraphSurface)d;
        surface.texts.Clear();
        if (e.Property == ProjectProperty)
        {
            surface.CancelGesture();
            surface.positions.Clear();
            if (surface.Project is { } project)
                for (var i = 0; i < project.Network.Nodes.Count; i++)
                {
                    var id = project.Network.Nodes[i].Id;
                    surface.positions[id] = project.Layout?.Positions.GetValueOrDefault(id) ?? new NodePosition(40 + (i % 5) * 208, 48 + (i / 5) * 144);
                }
            // Applying inspector edits replaces the immutable project during selection.
            // Keep the origin when it still exists so that the destination click completes the edge.
            if (surface.connectionOrigin is { } origin && !surface.positions.ContainsKey(origin)) surface.connectionOrigin = null;
        }
        if (e.Property == SnapshotProperty)
        {
            surface.states.Clear();
            if (surface.Snapshot is { } snapshot)
                foreach (var node in snapshot.Nodes) surface.states[node.Id] = node;
        }
        surface.InvalidateVisual();
    }

    private static void ConnectingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var s = (GraphSurface)d;
        s.CancelGesture();
        s.connectionOrigin = null;
        s.Cursor = (bool)e.NewValue ? Cursors.Cross : Cursors.Arrow;
        s.InstructionChanged?.Invoke((bool)e.NewValue ? "Seleccione el origen y después el destino. Escape cancela." : "Arrastre objetos para moverlos; arrastre el fondo para desplazar.");
        s.InvalidateVisual();
    }

    public NodePosition NextPlacement()
    {
        var center = World(new Point(ActualWidth / 2, ActualHeight / 2)) - new Vector(NodeWidth / 2, NodeHeight / 2);
        var candidate = Clamp(center);
        for (var ring = 0; ring <= 8; ring++)
            for (var step = 0; step < (ring == 0 ? 1 : 8); step++)
            {
                var angle = step * Math.PI / 4;
                candidate = Clamp(center + new Vector(Math.Round(Math.Cos(angle) * ring) * (NodeWidth + 32), Math.Round(Math.Sin(angle) * ring) * (NodeHeight + 32)));
                var bounds = new Rect(candidate.X - 12, candidate.Y - 12, NodeWidth + 24, NodeHeight + 24);
                if (!positions.Values.Any(p => bounds.IntersectsWith(new Rect(p.X, p.Y, NodeWidth, NodeHeight)))) return candidate;
            }
        return candidate;
    }

    public void FitToContent()
    {
        if (positions.Count == 0 || ActualWidth < 1 || ActualHeight < 1) return;
        var minX = positions.Values.Min(p => p.X); var minY = positions.Values.Min(p => p.Y);
        var width = positions.Values.Max(p => p.X) + NodeWidth - minX;
        var height = positions.Values.Max(p => p.Y) + NodeHeight - minY;
        zoom = Math.Clamp(Math.Min(Math.Max(1, ActualWidth - 80) / width, Math.Max(1, ActualHeight - 80) / height), .1, 2.5);
        pan = new Vector((ActualWidth - width * zoom) / 2 - minX * zoom, (ActualHeight - height * zoom) / 2 - minY * zoom);
        ZoomChanged?.Invoke(zoom);
        InvalidateVisual();
    }

    private Point World(Point p) => new((p.X - pan.X) / zoom, (p.Y - pan.Y) / zoom);
    private static NodePosition Clamp(Point p) => new(Math.Clamp(p.X, 0, NodePosition.MaxCoordinate), Math.Clamp(p.Y, 0, NodePosition.MaxCoordinate));
    private NodePosition Position(string id) => id == dragging ? preview : positions[id];
    private string? Hit(Point screen)
    {
        if (Project is null) return null;
        var p = World(screen);
        for (var i = Project.Network.Nodes.Count - 1; i >= 0; i--)
        {
            var id = Project.Network.Nodes[i].Id; var at = Position(id);
            if (new Rect(at.X, at.Y, NodeWidth, NodeHeight).Contains(p)) return id;
        }
        return null;
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        dc.DrawRectangle(Paper, null, new Rect(RenderSize));
        var spacing = 24 * zoom;
        if (spacing < 10) spacing *= 4;
        for (var x = ((pan.X % spacing) + spacing) % spacing; x < ActualWidth; x += spacing)
            for (var y = ((pan.Y % spacing) + spacing) % spacing; y < ActualHeight; y += spacing)
                dc.DrawEllipse(Grid, null, new Point(x, y), .8, .8);
        if (Project is null || Project.Network.Nodes.Count == 0)
        {
            dc.DrawText(Text("Agrega una entrada, una cola, una máquina o una salida.", 14, false, true), new Point(24, 24));
            return;
        }
        dc.PushTransform(new MatrixTransform(zoom, 0, 0, zoom, pan.X, pan.Y));
        var topLeft = World(new Point());
        var viewport = new Rect(topLeft, new Size(ActualWidth / zoom, ActualHeight / zoom));
        viewport.Inflate(12 / zoom, 12 / zoom);
        foreach (var node in Project.Network.Nodes)
            foreach (var route in node.Routing.Routes)
            {
                if (!positions.ContainsKey(route.TargetId)) continue;
                var from = Position(node.Id); var to = Position(route.TargetId);
                DrawLink(dc, new Point(from.X + NodeWidth, from.Y + NodeHeight / 2), new Point(to.X, to.Y + NodeHeight / 2), viewport);
            }
        if (connectionOrigin is { } origin && positions.ContainsKey(origin))
        {
            var from = Position(origin);
            DrawLink(dc, new Point(from.X + NodeWidth, from.Y + NodeHeight / 2), World(pointer), viewport);
        }
        foreach (var node in Project.Network.Nodes)
        {
            var p = Position(node.Id); var rect = new Rect(p.X, p.Y, NodeWidth, NodeHeight);
            if (!viewport.IntersectsWith(rect)) continue;
            var role = Kind(node); var color = Roles[(int)role];
            dc.DrawRoundedRectangle(White, node.Id == SelectedNodeId || node.Id == connectionOrigin ? Selection : Border, rect, 4, 4);
            dc.DrawEllipse(color, null, new Point(p.X + 18, p.Y + 19), 5, 5);
            if (zoom < .45) continue;
            dc.DrawText(Text(RoleName(role), 12, true, true), new Point(p.X + 30, p.Y + 10));
            dc.DrawText(Text(node.Id, 14, true, false), new Point(p.X + 12, p.Y + 30));
            var status = "Sin ejecutar";
            if (states.TryGetValue(node.Id, out var state))
                status = role == FlowNodeKind.Sink ? $"Recibidos: {state.ReceivedCount:N0}" : $"{(state.IsBlocked ? "Bloqueado" : state.IsProcessing ? "Procesando" : "Disponible")} · {state.Content:N0}";
            dc.DrawText(Text(status, 11, false, true), new Point(p.X + 12, p.Y + 58));
        }
        dc.Pop();
        if (IsKeyboardFocused) dc.DrawRectangle(null, FocusBorder, new Rect(.5, .5, Math.Max(0, ActualWidth - 1), Math.Max(0, ActualHeight - 1)));
    }

    private void DrawLink(DrawingContext dc, Point start, Point end, Rect viewport)
    {
        var bend = Math.Max(40, Math.Abs(end.X - start.X) * .45);
        var bounds = new Rect(new Point(Math.Min(start.X, end.X) - bend, Math.Min(start.Y, end.Y) - 8), new Point(Math.Max(start.X, end.X) + bend, Math.Max(start.Y, end.Y) + 8));
        if (!viewport.IntersectsWith(bounds)) return;
        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open()) { ctx.BeginFigure(start, false, false); ctx.BezierTo(start + new Vector(bend, 0), end - new Vector(bend, 0), end, true, false); }
        geometry.Freeze(); dc.DrawGeometry(null, Link, geometry);
        var arrow = new StreamGeometry();
        using (var ctx = arrow.Open()) { ctx.BeginFigure(end, true, true); ctx.LineTo(end + new Vector(-9, -4), true, false); ctx.LineTo(end + new Vector(-9, 4), true, false); }
        arrow.Freeze(); dc.DrawGeometry(Muted, null, arrow);
    }

    private FormattedText Text(string value, double size, bool bold, bool muted)
    {
        var key = (value, size, bold, muted);
        if (!texts.TryGetValue(key, out var text))
        {
            text = new FormattedText(value, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, bold ? Strong : Normal, size, muted ? Muted : Ink, VisualTreeHelper.GetDpi(this).PixelsPerDip)
            { MaxTextWidth = size == 14 ? NodeWidth - 24 : size == 11 ? NodeWidth - 24 : 520, MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis };
            texts[key] = text;
        }
        return text;
    }

    private static FlowNodeKind Kind(FlowNodeDefinition node) => node switch { SourceNodeDefinition => FlowNodeKind.Source, QueueNodeDefinition => FlowNodeKind.Queue, ProcessorNodeDefinition => FlowNodeKind.Processor, _ => FlowNodeKind.Sink };
    private static string RoleName(FlowNodeKind kind) => kind switch { FlowNodeKind.Source => "Entrada", FlowNodeKind.Queue => "Cola", FlowNodeKind.Processor => "Máquina", _ => "Salida" };

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        Focus(); pressed = pointer = e.GetPosition(this);
        var id = Hit(pressed);
        if (SelectionRequest?.Invoke(id) == false) { e.Handled = true; return; }
        SetCurrentValue(SelectedNodeIdProperty, id);
        if (IsConnecting)
        {
            if (id is null) connectionOrigin = null;
            else if (connectionOrigin is null) { connectionOrigin = id; InstructionChanged?.Invoke("Seleccione el destino. Escape cancela la conexión."); }
            else if (connectionOrigin != id)
            {
                var origin = connectionOrigin; connectionOrigin = null;
                ConnectionRequested?.Invoke(origin, id);
            }
            InvalidateVisual(); e.Handled = true; return;
        }
        if (id is not null) { dragging = id; originalPosition = preview = positions[id]; }
        else { panning = true; originalPan = pan; Cursor = Cursors.ScrollAll; }
        CaptureMouse(); e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e); pointer = e.GetPosition(this);
        if (dragging is not null)
        {
            var delta = (pointer - pressed) / zoom;
            preview = Clamp(new Point(originalPosition.X + delta.X, originalPosition.Y + delta.Y));
        }
        else if (panning) pan = originalPan + (pointer - pressed);
        else if (connectionOrigin is null) return;
        InvalidateVisual();
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        var id = dragging; var position = preview;
        var moved = id is not null && (e.GetPosition(this) - pressed).Length >= 3 && position != originalPosition;
        CancelGesture();
        if (moved) MoveRequested?.Invoke(id!, position);
        e.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e) { base.OnLostMouseCapture(e); dragging = null; panning = false; Cursor = IsConnecting ? Cursors.Cross : Cursors.Arrow; InvalidateVisual(); }
    private void CancelGesture() { dragging = null; panning = false; if (IsMouseCaptured) ReleaseMouseCapture(); Cursor = IsConnecting ? Cursors.Cross : Cursors.Arrow; InvalidateVisual(); }
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        if (IsMouseCaptured) return;
        var cursor = e.GetPosition(this); var before = World(cursor);
        zoom = Math.Clamp(zoom * Math.Pow(1.15, e.Delta / 120d), .1, 2.5);
        pan = new Vector(cursor.X - before.X * zoom, cursor.Y - before.Y * zoom);
        ZoomChanged?.Invoke(zoom); InvalidateVisual(); e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape)
        {
            CancelGesture(); connectionOrigin = null;
            InstructionChanged?.Invoke(IsConnecting ? "Conexión cancelada. Seleccione un origen." : "Movimiento cancelado."); e.Handled = true;
        }
    }
    protected override void OnDragOver(DragEventArgs e) { base.OnDragOver(e); e.Effects = e.Data.GetDataPresent(NodeDragFormat) && !IsConnecting ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; }
    protected override void OnDrop(DragEventArgs e)
    {
        base.OnDrop(e);
        if (!IsConnecting && e.Data.GetData(NodeDragFormat) is FlowNodeKind kind && Enum.IsDefined(kind))
            AddRequested?.Invoke(kind, Clamp(World(e.GetPosition(this)) - new Vector(NodeWidth / 2, NodeHeight / 2)));
        e.Handled = true;
    }
    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi) { base.OnDpiChanged(oldDpi, newDpi); texts.Clear(); InvalidateVisual(); }
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e) { base.OnGotKeyboardFocus(e); InvalidateVisual(); }
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e) { base.OnLostKeyboardFocus(e); InvalidateVisual(); }
}
