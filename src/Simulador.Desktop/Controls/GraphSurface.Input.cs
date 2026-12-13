using System.Windows;
using System.Windows.Input;
using Simulador.Application;
using Simulador.Model;

namespace Simulador.Desktop.Controls;

public sealed partial class GraphSurface
{
    internal event Action<string>? InspectRequested;
    private double dragMinX, dragMaxX, dragMinY, dragMaxY;

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        Focus();
        pressed = pointer = e.GetPosition(this);
        if (PickPlanPoint(pressed)) { e.Handled = true; return; }
        var id = Hit(pressed);
        var toggle = !IsConnecting && Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        if (!IsConnecting && id is null && Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            selectingArea = true;
            CaptureMouse();
            e.Handled = true;
            return;
        }
        if (IsConnecting)
        {
            ChooseConnectionEndpoint(id);
            e.Handled = true;
            return;
        }
        if (id is null && !toggle && RoutePicked is not null && RouteAt(pressed) is { } route)
        {
            RoutePicked(route.From, route.To);
            e.Handled = true;
            return;
        }
        if (e.ClickCount == 2 && !toggle && id != null && AllowEditing && InspectRequested != null)
        {
            InspectRequested(id);
            e.Handled = true;
            return;
        }
        if (SelectionRequest?.Invoke(id, toggle, !toggle) == false) { e.Handled = true; return; }
        if (toggle && id is not null) { e.Handled = true; return; }
        if (id is not null && AllowEditing)
        {
            dragOrigins.Clear();
            var group = SelectedNodeIds is { Count: > 0 } set && set.Contains(id) ? set : new HashSet<string> { id };
            foreach (var selected in group)
                if (positions.TryGetValue(selected, out var position)) dragOrigins.Add(selected, position);
            if (dragOrigins.Count == 0) { e.Handled = true; return; }
            dragAnchor = dragOrigins.ContainsKey(id) ? id : dragOrigins.Keys.First();
            dragOffset = new Vector();
            dragMinX = dragOrigins.Values.Min(p => p.X);
            dragMaxX = dragOrigins.Values.Max(p => p.X);
            dragMinY = dragOrigins.Values.Min(p => p.Y);
            dragMaxY = dragOrigins.Values.Max(p => p.Y);
        }
        else { panning = true; originalPan = pan; Cursor = Cursors.ScrollAll; }
        CaptureMouse();
        e.Handled = true;
    }

    internal void ChooseConnectionEndpoint(string? id)
    {
        if (!IsConnecting || !AllowEditing) return;
        if (id is null)
        {
            SetConnectionOrigin(null);
            return;
        }
        if (!nodes.ContainsKey(id)) return;
        if (connectionOrigin is null)
        {
            if (SelectionRequest?.Invoke(id, false, false) == false) return;
            SetConnectionOrigin(id);
            return;
        }
        if (connectionOrigin == id)
        {
            InstructionChanged?.Invoke("Elige un destino diferente del origen.");
            return;
        }
        var origin = connectionOrigin;
        SetConnectionOrigin(null);
        ConnectionRequested?.Invoke(origin, id);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        pointer = e.GetPosition(this);
        PointerMoved?.Invoke(pointer.X >= RulerSize && pointer.Y >= RulerSize ? Clamped(World(pointer)) : null);
        if (dragOrigins.Count > 0 && dragAnchor is { } anchor)
        {
            // The anchor's centre lands on the grid; the rest of the group keeps its distances to it.
            var origin = dragOrigins[anchor];
            var delta = (pointer - pressed) / Scale;
            var target = Snapped(new Point(origin.X + delta.X, origin.Y + delta.Y));
            dragOffset = new Vector(Math.Clamp(target.X - origin.X, -dragMinX, NodePosition.MaxCoordinate - dragMaxX),
                Math.Clamp(target.Y - origin.Y, -dragMinY, NodePosition.MaxCoordinate - dragMaxY));
        }
        else if (panning) pan = originalPan + (pointer - pressed);
        else if (!selectingArea && connectionOrigin is null) return;
        InvalidateVisual();
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        PointerMoved?.Invoke(null);
    }

    private static NodePosition Clamped(Point world) => new(Math.Clamp(world.X, 0, NodePosition.MaxCoordinate), Math.Clamp(world.Y, 0, NodePosition.MaxCoordinate));

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (planPick is not null) { e.Handled = true; return; }
        IReadOnlyDictionary<string, NodePosition>? moved = null;
        string[]? selected = null;
        if (selectingArea)
        {
            var area = new Rect(World(pressed), World(e.GetPosition(this)));
            selected = nodes.Keys.Where(id => area.IntersectsWith(Footprint(id))).ToArray();
        }
        else if (dragOrigins.Count > 0 && (e.GetPosition(this) - pressed).Length >= 3 && dragOffset.LengthSquared > 0)
            moved = dragOrigins.ToDictionary(pair => pair.Key, pair => new NodePosition(Math.Round(pair.Value.X + dragOffset.X, 9), Math.Round(pair.Value.Y + dragOffset.Y, 9)), StringComparer.Ordinal);

        CancelGesture();
        if (selected is not null) SelectionSetRequest?.Invoke(selected);
        if (moved is not null) MoveRequested?.Invoke(moved);
        e.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        dragOrigins.Clear();
        dragAnchor = null;
        panning = selectingArea = false;
        Cursor = IsConnecting ? Cursors.Cross : Cursors.Arrow;
        InvalidateVisual();
    }

    private void CancelGesture()
    {
        dragOrigins.Clear();
        dragAnchor = null;
        panning = selectingArea = false;
        if (IsMouseCaptured) ReleaseMouseCapture();
        Cursor = IsConnecting ? Cursors.Cross : Cursors.Arrow;
        InvalidateVisual();
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        if (IsMouseCaptured) return;
        var cursor = e.GetPosition(this);
        var before = World(cursor);
        zoom = Math.Clamp(zoom * Math.Pow(1.15, e.Delta / 120d), MinZoom, MaxZoom);
        pan = new Vector(cursor.X - before.X * Scale, cursor.Y - before.Y * Scale);
        ZoomChanged?.Invoke(zoom);
        InvalidateVisual();
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key != Key.Escape) return;
        if (CancelPlanPick())
        {
            InstructionChanged?.Invoke("Herramienta de plano cancelada.");
            e.Handled = true;
            return;
        }
        CancelGesture();
        SetConnectionOrigin(null);
        InstructionChanged?.Invoke(IsConnecting ? "Conexión cancelada. Seleccione un origen." : "Movimiento o selección cancelados.");
        e.Handled = true;
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        e.Effects = e.Data.GetDataPresent(NodeDragFormat) && !IsConnecting && AllowEditing ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    protected override void OnDrop(DragEventArgs e)
    {
        base.OnDrop(e);
        if (!IsConnecting && AllowEditing && e.Data.GetData(NodeDragFormat) is ValueTuple<FlowNodeKind, MachinePreset> item && Enum.IsDefined(item.Item1) && Enum.IsDefined(item.Item2))
            AddRequested?.Invoke(item.Item1, Snapped(World(e.GetPosition(this))), item.Item2);
        e.Handled = true;
    }

    /// <summary>Panels opening or closing keep the middle of the view on the same spot of the plant.</summary>
    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        if (sizeInfo.PreviousSize.Width > 0 && sizeInfo.PreviousSize.Height > 0)
            pan += new Vector((sizeInfo.NewSize.Width - sizeInfo.PreviousSize.Width) / 2, (sizeInfo.NewSize.Height - sizeInfo.PreviousSize.Height) / 2);
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi) { base.OnDpiChanged(oldDpi, newDpi); texts.Clear(); planDrawings.Clear(); InvalidateVisual(); }
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e) { base.OnGotKeyboardFocus(e); InvalidateVisual(); }
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e) { base.OnLostKeyboardFocus(e); InvalidateVisual(); }
}
