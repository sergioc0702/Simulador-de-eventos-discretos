using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Simulador.Application;
using Simulador.Desktop.Rendering;

namespace Simulador.Desktop.Controls;

public sealed partial class GraphSurface
{
    private static readonly Pen WallStroke = Stroke(Brushes.DarkSlateGray, 4);
    private static readonly Pen MeasureStroke = Stroke(Brushes.DarkCyan, 2);
    private PlanBackground? backgroundSource;
    private BitmapSource? backgroundImage;
    private Action<NodePosition>? planPick;
    private NodePosition? planMark;
    private (NodePosition Start, NodePosition End)? measurement;

    internal void BeginPlanPick(string instruction, Action<NodePosition> pick, NodePosition? mark = null)
    {
        CancelGesture();
        planPick = pick;
        planMark = mark;
        measurement = null;
        Cursor = Cursors.Cross;
        InstructionChanged?.Invoke(instruction);
        Focus();
        InvalidateVisual();
    }

    internal bool CancelPlanPick()
    {
        var hadTool = planPick is not null || planMark.HasValue || measurement.HasValue;
        planPick = null;
        planMark = null;
        measurement = null;
        if (hadTool) CancelGesture();
        return hadTool;
    }

    internal bool PickPlanPoint(Point screen)
    {
        if (planPick is not { } pick) return false;
        if (screen.X < RulerSize || screen.Y < RulerSize) return true;
        var world = World(screen);
        var point = new NodePosition(world.X, world.Y);
        if (point.X < 0 || point.Y < 0 || point.X > NodePosition.MaxCoordinate || point.Y > NodePosition.MaxCoordinate)
        {
            InstructionChanged?.Invoke("Elige un punto dentro de las coordenadas positivas del plano.");
            return true;
        }

        CancelPlanPick();
        pick(point);
        return true;
    }

    internal void ShowMeasurement(NodePosition start, NodePosition end)
    {
        measurement = (start, end);
        InvalidateVisual();
    }

    internal SavedPlanView CapturePlanView(string name)
    {
        var center = World(new Point((ActualWidth + RulerSize) / 2, (ActualHeight + RulerSize) / 2));
        return new(name, new(center.X, center.Y), zoom);
    }

    internal void RestorePlanView(SavedPlanView view)
    {
        CancelPlanPick();
        zoom = view.Zoom;
        pan = new Vector((ActualWidth + RulerSize) / 2 - view.Center.X * Scale,
            (ActualHeight + RulerSize) / 2 - view.Center.Y * Scale);
        ZoomChanged?.Invoke(zoom);
        InvalidateVisual();
    }

    private Rect PlanBounds()
    {
        var bounds = Rect.Empty;
        if (Project?.Plan is not { } plan) return bounds;
        if (plan.Background is { } background)
            bounds.Union(new Rect(0, 0, background.WidthMetres, background.HeightMetres));
        foreach (var wall in plan.Walls)
            bounds.Union(new Rect(new Point(wall.Start.X, wall.Start.Y), new Point(wall.End.X, wall.End.Y)));
        foreach (var label in plan.Labels)
            bounds.Union(new Point(label.Position.X, label.Position.Y));
        return bounds;
    }

    private void DrawPlanBackground(DrawingContext dc)
    {
        var source = Project?.Plan?.Background;
        if (source is null || backgroundSource is null || !backgroundSource.Bytes.Equals(source.Bytes))
        {
            backgroundImage = null;
            if (source is not null)
            {
                try { backgroundImage = PlanBitmap.Decode(source.Bytes.ToArray()); }
                catch (Exception error) when (error is IOException or FormatException or ArgumentException or NotSupportedException or COMException) { }
            }
        }
        backgroundSource = source;
        if (source is null) return;
        if (backgroundImage is null)
        {
            dc.DrawText(Text("No se pudo leer la imagen. Importa un PNG o JPEG válido desde Plano 2D.", 13, false, Muted),
                new Point(RulerSize + 24, RulerSize + 24));
            return;
        }
        dc.PushOpacity(.65);
        dc.DrawImage(backgroundImage, Screen(new Rect(0, 0, source.WidthMetres, source.HeightMetres)));
        dc.Pop();
    }

    private void DrawPlanAnnotations(DrawingContext dc)
    {
        if (Project?.Plan is not { } plan) return;
        foreach (var wall in plan.Walls)
            dc.DrawLine(WallStroke, Screen(wall.Start.X, wall.Start.Y), Screen(wall.End.X, wall.End.Y));
        foreach (var label in plan.Labels)
            DrawPlanText(dc, label.Text, Screen(label.Position.X, label.Position.Y));
    }

    private void DrawPlanMeasurement(DrawingContext dc)
    {
        if (planMark is { } mark && measurement is null)
            dc.DrawEllipse(Brushes.White, MeasureStroke, Screen(mark.X, mark.Y), 4, 4);
        if (measurement is not { } range) return;
        var start = Screen(range.Start.X, range.Start.Y);
        var end = Screen(range.End.X, range.End.Y);
        dc.DrawLine(MeasureStroke, start, end);
        dc.DrawEllipse(Brushes.White, MeasureStroke, start, 4, 4);
        dc.DrawEllipse(Brushes.White, MeasureStroke, end, 4, 4);
        DrawPlanText(dc, $"{PlantPlan.Distance(range.Start, range.End):0.###} m", start + (end - start) / 2 + new Vector(5, -22));
    }

    private void DrawPlanText(DrawingContext dc, string value, Point point)
    {
        var text = Text(value, 13, true, Brushes.DarkSlateGray);
        dc.DrawRoundedRectangle(Brushes.WhiteSmoke, null, new Rect(point, new Size(text.Width + 10, text.Height + 4)), 3, 3);
        dc.DrawText(text, point + new Vector(5, 2));
    }
}
