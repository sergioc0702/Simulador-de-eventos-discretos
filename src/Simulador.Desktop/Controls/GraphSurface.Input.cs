using System.Windows;
using System.Windows.Input;
using Simulador.Application;
using Simulador.Model;

namespace Simulador.Desktop.Controls;

public sealed partial class GraphSurface
{
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        Focus();
        pressed = pointer = e.GetPosition(this);
        var id = Hit(pressed);
        var toggle = !IsConnecting && Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        if (!IsConnecting && id is null && Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            selectingArea = true;
            CaptureMouse();
            e.Handled = true;
            return;
        }
        if (SelectionRequest?.Invoke(id, toggle, !IsConnecting && !toggle) == false) { e.Handled = true; return; }
        if (IsConnecting)
        {
            if (id is null) connectionOrigin = null;
            else if (connectionOrigin is null) { connectionOrigin = id; InstructionChanged?.Invoke("Seleccione el destino. Escape cancela la conexión."); }
            else if (connectionOrigin != id)
            {
                var origin = connectionOrigin;
                connectionOrigin = null;
                ConnectionRequested?.Invoke(origin, id);
            }
            InvalidateVisual();
            e.Handled = true;
            return;
        }
        if (toggle && id is not null) { e.Handled = true; return; }
        if (id is not null)
        {
            dragOrigins.Clear();
            foreach (var selected in SelectedNodeIds ?? new HashSet<string> { id })
                if (positions.TryGetValue(selected, out var position)) dragOrigins.Add(selected, position);
            if (dragOrigins.Count == 0) { e.Handled = true; return; }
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

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        pointer = e.GetPosition(this);
        if (dragOrigins.Count > 0)
        {
            var delta = (pointer - pressed) / zoom;
            // Clamp the common delta, preserving all distances within the group.
            dragOffset = new Vector(Math.Clamp(delta.X, -dragMinX, NodePosition.MaxCoordinate - dragMaxX),
                Math.Clamp(delta.Y, -dragMinY, NodePosition.MaxCoordinate - dragMaxY));
        }
        else if (panning) pan = originalPan + (pointer - pressed);
        else if (!selectingArea && connectionOrigin is null) return;
        InvalidateVisual();
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        IReadOnlyDictionary<string, NodePosition>? moved = null;
        string[]? selected = null;
        if (selectingArea)
        {
            var area = new Rect(World(pressed), World(e.GetPosition(this)));
            selected = positions.Where(pair => area.IntersectsWith(new Rect(pair.Value.X, pair.Value.Y, NodeWidth, NodeHeight))).Select(pair => pair.Key).ToArray();
        }
        else if (dragOrigins.Count > 0 && (e.GetPosition(this) - pressed).Length >= 3 && dragOffset.LengthSquared > 0)
            moved = dragOrigins.ToDictionary(pair => pair.Key, pair => new NodePosition(pair.Value.X + dragOffset.X, pair.Value.Y + dragOffset.Y), StringComparer.Ordinal);

        CancelGesture();
        if (selected is not null) SelectionSetRequest?.Invoke(selected);
        if (moved is not null) MoveRequested?.Invoke(moved);
        e.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        dragOrigins.Clear();
        panning = selectingArea = false;
        Cursor = IsConnecting ? Cursors.Cross : Cursors.Arrow;
        InvalidateVisual();
    }

    private void CancelGesture()
    {
        dragOrigins.Clear();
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
        zoom = Math.Clamp(zoom * Math.Pow(1.15, e.Delta / 120d), .1, 2.5);
        pan = new Vector(cursor.X - before.X * zoom, cursor.Y - before.Y * zoom);
        ZoomChanged?.Invoke(zoom);
        InvalidateVisual();
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key != Key.Escape) return;
        CancelGesture();
        connectionOrigin = null;
        InstructionChanged?.Invoke(IsConnecting ? "Conexión cancelada. Seleccione un origen." : "Movimiento o selección cancelados.");
        e.Handled = true;
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        e.Effects = e.Data.GetDataPresent(NodeDragFormat) && !IsConnecting ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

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
