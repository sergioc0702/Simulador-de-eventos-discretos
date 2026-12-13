using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Simulador.Application;
using Simulador.Engine;
using Simulador.Model;

namespace Simulador.Desktop.Controls;

/// <summary>
/// The plant drawn to scale: layout positions are element centres in metres and every element
/// occupies its real footprint. One retained drawing surface; nodes and entities never create controls.
/// Everything is drawn in screen coordinates so text and strokes stay crisp at any zoom.
/// </summary>
public sealed partial class GraphSurface : FrameworkElement
{
    public const string NodeDragFormat = "Simulador.NodeKind";
    /// <summary>Screen pixels per metre at 100 % zoom.</summary>
    public const double PixelsPerMetre = 24;
    /// <summary>Thickness of the rulers along the top and left edges.</summary>
    public const double RulerSize = 22;
    private const double MinZoom = SavedPlanView.MinZoom, MaxZoom = SavedPlanView.MaxZoom;
    public static readonly DependencyProperty ProjectProperty = DependencyProperty.Register(nameof(Project), typeof(SimulationProject), typeof(GraphSurface), new FrameworkPropertyMetadata(null, Changed));
    public static readonly DependencyProperty SnapshotProperty = DependencyProperty.Register(nameof(Snapshot), typeof(NetworkSnapshot), typeof(GraphSurface), new FrameworkPropertyMetadata(null, Changed));
    /// <summary>What moves at the snapshot's instant: belt parts, vehicles and machine progress.</summary>
    public static readonly DependencyProperty MotionProperty = DependencyProperty.Register(nameof(Motion), typeof(PlantMotion), typeof(GraphSurface), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, MotionChanged));
    public static readonly DependencyProperty SelectedNodeIdProperty = DependencyProperty.Register(nameof(SelectedNodeId), typeof(string), typeof(GraphSurface), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));
    public static readonly DependencyProperty SelectedNodeIdsProperty = DependencyProperty.Register(nameof(SelectedNodeIds), typeof(IReadOnlySet<string>), typeof(GraphSurface), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, SelectionChanged));
    public static readonly DependencyProperty IsConnectingProperty = DependencyProperty.Register(nameof(IsConnecting), typeof(bool), typeof(GraphSurface), new FrameworkPropertyMetadata(false, ConnectingChanged));
    private static readonly DependencyPropertyKey ConnectionInstructionPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ConnectionInstruction), typeof(string), typeof(GraphSurface), new FrameworkPropertyMetadata("Conectar · Elige el origen"));
    public static readonly DependencyProperty ConnectionInstructionProperty = ConnectionInstructionPropertyKey.DependencyProperty;
    public string ConnectionInstruction => (string)GetValue(ConnectionInstructionProperty);
    public static readonly DependencyProperty SnapToGridProperty = DependencyProperty.Register(nameof(SnapToGrid), typeof(bool), typeof(GraphSurface), new FrameworkPropertyMetadata(true));
    public static readonly DependencyProperty ShowDimensionsProperty = DependencyProperty.Register(nameof(ShowDimensions), typeof(bool), typeof(GraphSurface), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty AllowEditingProperty = DependencyProperty.Register(nameof(AllowEditing), typeof(bool), typeof(GraphSurface), new FrameworkPropertyMetadata(true, ConnectingChanged));
    /// <summary>Off while running or analysing: elements can be selected and the view moved, but nothing is moved, added or connected.</summary>
    public bool AllowEditing { get => (bool)GetValue(AllowEditingProperty); set => SetValue(AllowEditingProperty, value); }
    public SimulationProject? Project { get => (SimulationProject?)GetValue(ProjectProperty); set => SetValue(ProjectProperty, value); }
    public NetworkSnapshot? Snapshot { get => (NetworkSnapshot?)GetValue(SnapshotProperty); set => SetValue(SnapshotProperty, value); }
    public PlantMotion? Motion { get => (PlantMotion?)GetValue(MotionProperty); set => SetValue(MotionProperty, value); }
    public string? SelectedNodeId { get => (string?)GetValue(SelectedNodeIdProperty); set => SetValue(SelectedNodeIdProperty, value); }
    public IReadOnlySet<string>? SelectedNodeIds { get => (IReadOnlySet<string>?)GetValue(SelectedNodeIdsProperty); set => SetValue(SelectedNodeIdsProperty, value); }
    public bool IsConnecting { get => (bool)GetValue(IsConnectingProperty); set => SetValue(IsConnectingProperty, value); }
    /// <summary>Moves land on the half-metre grid.</summary>
    public bool SnapToGrid { get => (bool)GetValue(SnapToGridProperty); set => SetValue(SnapToGridProperty, value); }
    /// <summary>Dimensions of the selected element and gaps to its neighbours (editing only).</summary>
    public bool ShowDimensions { get => (bool)GetValue(ShowDimensionsProperty); set => SetValue(ShowDimensionsProperty, value); }
    public Func<string?, bool, bool, bool>? SelectionRequest { get; set; }
    public Func<IEnumerable<string>, bool>? SelectionSetRequest { get; set; }
    public event Action<FlowNodeKind, NodePosition, MachinePreset>? AddRequested;
    public event Action<IReadOnlyDictionary<string, NodePosition>>? MoveRequested;
    public event Action<string, string>? ConnectionRequested;
    public event Action<double>? ZoomChanged;
    public event Action<string>? InstructionChanged;
    /// <summary>The pointer's position on the plant, in metres; null when it leaves the plant.</summary>
    public event Action<NodePosition?>? PointerMoved;

    private static SolidColorBrush Brush(string color) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)); b.Freeze(); return b; }
    private static Pen Stroke(Brush brush, double width) { var p = new Pen(brush, width); p.Freeze(); return p; }
    private static Pen DashedStroke(Brush brush, double width) { var p = new Pen(brush, width) { DashStyle = new DashStyle([4, 3], 0) }; p.Freeze(); return p; }
    private static readonly Brush Paper = Brush("#F5F8FA"), Ink = Brush("#152733"), Muted = Brush("#475F70"), Accent = Brush("#006862"),
        SelectionFill = Brush("#2600BBAE"), White = Brushes.White, RulerFill = Brush("#EDF2F6"), BeltFill = Brush("#E9EDF0"), Item = Brush("#735B19"), Setup = Brush("#B7791F");
    private static readonly Pen RouteHighlight = Stroke(Accent, 3), RoutePreview = DashedStroke(Accent, 1.8);
    private static readonly Pen VehicleEdge = Stroke(Brushes.White, 1.2);
    private static readonly Brush[] Roles = [Brush("#126A58"), Brush("#735B19"), Brush("#176B91"), Brush("#654E87"), Brush("#9A4A2F"), Brush("#56606B"), Brush("#8C3B6E"), Brush("#5B6F7E"), Brush("#4D6B2E"),
        // Logic blocks share indigo (the glyph tells them apart); resources are crimson.
        Brush("#4A55A2"), Brush("#4A55A2"), Brush("#4A55A2"), Brush("#4A55A2"), Brush("#4A55A2"), Brush("#A33B4C")];
    /// <summary>The colour of each kind of element, shared with the 3D view.</summary>
    internal static Color RoleColor(FlowNodeKind kind) => ((SolidColorBrush)Roles[(int)kind]).Color;
    // A stored part that has not yet stayed its minimum time: a paler part.
    private static readonly Brush Staying = Brush("#C9B88A");
    // A machine outside its work periods during a run.
    private static readonly Brush OffShiftFill = Brush("#E6EBEF");
    // Aisles: a 1 m band in a light grey under everything else.
    private static readonly Brush AisleFill = Brush("#DDE4E9"), ExclusiveAisleFill = Brush("#F0D08B");
    private static readonly Pen Border = Stroke(Brush("#8EA396"), 1.2), Link = Stroke(Muted, 1.6), Selection = Stroke(Accent, 2.5), FocusBorder = Stroke(Accent, 1),
        MinorGrid = Stroke(Brush("#E4EBF1"), 1), MajorGrid = Stroke(Brush("#C7D4DF"), 1), RulerEdge = Stroke(Brush("#C7D3DD"), 1),
        MinorTick = Stroke(Brush("#8EA396"), 1), MajorTick = Stroke(Muted, 1), Roller = Stroke(Brush("#B7C2CA"), 1), Dimension = Stroke(Accent, 1.2),
        ScaleInk = Stroke(Ink, 1.2);
    // Operator assignments are not entity flow: a dashed line without arrow, in the operators' color.
    private static readonly Pen OperatorLink = DashedStroke(Roles[4], 1.4);
    // Carried by transporters: dashed in the transporters' colour, with the centre-to-centre distance.
    private static readonly Pen TransportLink = DashedStroke(Roles[6], 1.8);
    // Units lent and given back: dashed in the resource's colour, from the resource to its blocks, without arrow.
    private static readonly Pen ResourceLink = DashedStroke(Roles[(int)FlowNodeKind.Resource], 1.4);
    private static readonly Typeface Normal = new("Segoe UI"), Strong = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private readonly Dictionary<string, NodePosition> positions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, FlowNodeDefinition> nodes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, NodeSnapshot> states = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IReadOnlyList<double>> beltParts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<WorkMotion>> work = new(StringComparer.Ordinal);
    // Types of the parts drawn, to paint those whose type has a colour: on belts, waiting in queues and on vehicles.
    private readonly Dictionary<string, IReadOnlyList<int>> beltTypes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IReadOnlyList<int>> waitingTypes = new(StringComparer.Ordinal);
    private readonly Dictionary<(string, int), IReadOnlyList<int>> cargoTypes = new();
    private IReadOnlyDictionary<int, Brush> partBrushes = new Dictionary<int, Brush>();

    private readonly Dictionary<string, IReadOnlyList<StorageSlot>> storedParts = new(StringComparer.Ordinal);

    private static void MotionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var surface = (GraphSurface)d;
        surface.beltParts.Clear();
        surface.work.Clear();
        surface.beltTypes.Clear();
        surface.waitingTypes.Clear();
        surface.cargoTypes.Clear();
        surface.storedParts.Clear();
        if (e.NewValue is not PlantMotion motion) return;
        foreach (var belt in motion.Belts)
        {
            surface.beltParts[belt.NodeId] = belt.Positions;
            surface.beltTypes[belt.NodeId] = belt.Types;
        }
        foreach (var rack in motion.Storage) surface.storedParts[rack.NodeId] = rack.Occupied;
        foreach (var waiting in motion.Waiting) surface.waitingTypes[waiting.NodeId] = waiting.Types;
        foreach (var cargo in motion.Cargo) surface.cargoTypes[(cargo.PoolId, cargo.Vehicle)] = cargo.Types;
        foreach (var progress in motion.Work)
        {
            if (!surface.work.TryGetValue(progress.NodeId, out var places)) surface.work[progress.NodeId] = places = [];
            places.Add(progress);
        }
    }
    private readonly Dictionary<(string, double, bool, Brush), FormattedText> texts = new();
    private double zoom = 1;
    private Vector pan = new(RulerSize + 24, RulerSize + 24);
    private Point pressed, pointer;
    private Vector originalPan;
    private string? connectionOrigin, dragAnchor;
    internal event Action<string, string>? RoutePicked;
    private readonly Dictionary<(string From, string To), (int Output, int Input)> ports = [];
    private (string From, string To)? highlightedConnection;

    private (Rect From, Rect To) RouteEnds(string from, string to)
    {
        var a = Screen(Footprint(from));
        var b = Screen(Footprint(to));
        if (ports.ContainsKey((to, from)))
        {
            var axis = Centre(b) - Centre(a);
            if (axis.Length > 1)
            {
                axis.Normalize();
                var offset = new Vector(-axis.Y, axis.X) * Math.Min(11, Math.Min(a.Height, b.Height) * .32);
                a.Offset(offset);
                b.Offset(offset);
            }
        }
        return (a, b);
    }

    internal (string From, string To)? RouteAt(Point point)
    {
        var best = 36d;
        (string From, string To)? result = null;
        foreach (var key in ports.Keys)
        {
            var (from, to) = RouteEnds(key.From, key.To);
            var a = Centre(from);
            var b = Centre(to);
            var d = b - a;
            if (d.LengthSquared < 1) continue;
            var t = Math.Clamp(Vector.Multiply(point - a, d) / d.LengthSquared, 0, 1);
            var distance = (point - (a + d * t)).LengthSquared;
            if (distance < best) { best = distance; result = key; }
        }
        return result;
    }

    private void DrawPorts(DrawingContext dc, Rect view)
    {
        foreach (var (key, pair) in ports)
        {
            if (key.From != SelectedNodeId && key.To != SelectedNodeId && key.From != connectionOrigin && highlightedConnection != key) continue;
            var (from, to) = RouteEnds(key.From, key.To);
            var a = Centre(from);
            var b = Centre(to);
            if ((b - a).LengthSquared < 1) continue;
            var start = Exit(from, a, b);
            var end = Exit(to, b, a);
            var d = end - start;
            if (d.Length < 34 || !view.IntersectsWith(Inflated(new Rect(start, end), 20, 20))) continue;
            d.Normalize();
            if ((end - start).Length < 84) Label($"S{pair.Output}→E{pair.Input}", start + (end - start) * .5);
            else
            {
                Label($"S{pair.Output}", start + d * 17);
                Label($"E{pair.Input}", end - d * 24);
            }
        }
        void Label(string value, Point at)
        {
            var text = Text(value, 10, true, White);
            var rect = new Rect(at.X - text.Width / 2 - 4, at.Y - 8, text.Width + 8, 16);
            dc.DrawRoundedRectangle(Accent, null, rect, 5, 5);
            dc.DrawText(text, new Point(rect.Left + 4, at.Y - text.Height / 2));
        }
    }

    internal void HighlightConnection((string From, string To)? link)
    {
        if (highlightedConnection == link) return;
        highlightedConnection = link;
        InvalidateVisual();
    }

    internal event Action<string?>? ConnectionOriginChanged;
    private void SetConnectionOrigin(string? id)
    {
        connectionOrigin = id;
        ConnectionOriginChanged?.Invoke(id);
        SetValue(ConnectionInstructionPropertyKey, id is null ? "Conectar · Elige el origen" : "Conectar · Elige el destino");
        InvalidateVisual();
    }
    private readonly Dictionary<string, NodePosition> dragOrigins = new(StringComparer.Ordinal);
    private Vector dragOffset;
    private bool panning, selectingArea;

    public GraphSurface()
    {
        Focusable = true;
        AllowDrop = true;
        ClipToBounds = true;
        IsVisibleChanged += (_, _) => { if (!IsVisible) CancelPlanPick(); };
        Cursor = Cursors.Arrow;
        System.Windows.Automation.AutomationProperties.SetName(this, "Planta de simulación en metros. Ctrl+clic agrega o quita selección. Mayús+arrastrar el fondo selecciona un área. Ctrl+A selecciona todo. Rueda para zoom.");
    }

    private double Scale => zoom * PixelsPerMetre;
    /// <summary>Zoom as a fraction of the 100 % scale.</summary>
    public double Zoom => zoom;

    private static void Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var surface = (GraphSurface)d;
        if (e.Property == ProjectProperty)
        {
            surface.CancelPlanPick();
            surface.CancelGesture();
            surface.positions.Clear();
            surface.nodes.Clear();
            surface.partBrushes = PartColors.From(surface.Project?.Network.Types ?? []);
            if (surface.Project is { } project)
                for (var i = 0; i < project.Network.Nodes.Count; i++)
                {
                    var node = project.Network.Nodes[i];
                    surface.nodes[node.Id] = node;
                    surface.positions[node.Id] = project.Layout?.Positions.GetValueOrDefault(node.Id) ?? PlantGeometry.DefaultPosition(i, 5);
                }
            foreach (var id in surface.planDrawings.Keys)
                if (!surface.nodes.ContainsKey(id)) surface.planDrawings.Remove(id);
            surface.ports.Clear();
            var inputs = new Dictionary<string, int>();
            if (surface.Project is { } model)
                foreach (var source in model.Network.Nodes)
                {
                    if (source is WaypointNodeDefinition) continue;
                    var output = 0;
                    foreach (var route in source.Routing.Routes)
                    {
                        output++;
                        if (!surface.nodes.ContainsKey(route.TargetId)) continue;
                        var input = inputs[route.TargetId] = inputs.GetValueOrDefault(route.TargetId) + 1;
                        surface.ports[(source.Id, route.TargetId)] = (output, input);
                    }
                }
            // Applying inspector edits replaces the immutable project during selection.
            // Keep the origin when it still exists so that the destination click completes the edge.
            if (surface.connectionOrigin is { } origin && !surface.positions.ContainsKey(origin)) surface.SetConnectionOrigin(null);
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
        s.CancelPlanPick();
        s.CancelGesture();
        s.SetConnectionOrigin(null);
        s.Cursor = s.IsConnecting ? Cursors.Cross : Cursors.Arrow;
        if (e.Property != IsConnectingProperty) return;
        s.InstructionChanged?.Invoke((bool)e.NewValue ? "Seleccione el origen y después el destino. Escape cancela." : "Arrastre objetos para moverlos; arrastre el fondo para desplazar.");
        s.InvalidateVisual();
    }

    private static void SelectionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((GraphSurface)d).CancelGesture();

    /// <summary>A free spot near the middle of the view for a new element, in metres.</summary>
    public NodePosition NextPlacement()
    {
        var centre = World(new Point((ActualWidth + RulerSize) / 2, (ActualHeight + RulerSize) / 2));
        for (var ring = 0; ring <= 8; ring++)
            for (var step = 0; step < (ring == 0 ? 1 : 8); step++)
            {
                var angle = step * Math.PI / 4;
                var candidate = Snapped(new Point(centre.X + Math.Round(Math.Cos(angle) * ring) * 6, centre.Y + Math.Round(Math.Sin(angle) * ring) * 5));
                var bounds = new Rect(candidate.X - 3, candidate.Y - 2.5, 6, 5);
                if (!nodes.Keys.Any(id => bounds.IntersectsWith(Footprint(id)))) return candidate;
            }
        return Snapped(centre);
    }

    public void FitToContent()
    {
        if (ActualWidth < 1 || ActualHeight < 1) return;
        var bounds = PlanBounds();
        foreach (var id in nodes.Keys) bounds.Union(Footprint(id));
        if (bounds.IsEmpty) return;
        bounds.Inflate(2, 2.5);
        var width = Math.Max(1, ActualWidth - RulerSize - 40); var height = Math.Max(1, ActualHeight - RulerSize - 40);
        zoom = Math.Clamp(Math.Min(width / bounds.Width, height / bounds.Height) / PixelsPerMetre, MinZoom, MaxZoom);
        pan = new Vector(RulerSize + 20 + (width - bounds.Width * Scale) / 2 - bounds.X * Scale, RulerSize + 20 + (height - bounds.Height * Scale) / 2 - bounds.Y * Scale);
        ZoomChanged?.Invoke(zoom);
        InvalidateVisual();
    }

    internal void PreviewConnectionTo(string id)
    {
        if (!positions.TryGetValue(id, out var position)) return;
        pointer = Screen(position.X, position.Y) - new Vector(14, 0);
        InvalidateVisual();
    }

    internal void FocusElement(string id, bool keepZoom = false)
    {
        if (!positions.TryGetValue(id, out var position) || ActualWidth <= RulerSize || ActualHeight <= RulerSize) return;
        if (!keepZoom) zoom = Math.Max(zoom, 0.75);
        pan = new Vector((ActualWidth + RulerSize) / 2 - position.X * Scale,
            (ActualHeight + RulerSize) / 2 - position.Y * Scale);
        ZoomChanged?.Invoke(zoom);
        InvalidateVisual();
    }

    private Point World(Point p) => new((p.X - pan.X) / Scale, (p.Y - pan.Y) / Scale);
    private Point Screen(double x, double y) => new(x * Scale + pan.X, y * Scale + pan.Y);
    private Rect Screen(Rect world) => new(Screen(world.X, world.Y), Screen(world.Right, world.Bottom));
    private NodePosition Snapped(Point world) => SnapToGrid
        ? new(Math.Min(PlantGeometry.Snap(world.X), NodePosition.MaxCoordinate), Math.Min(PlantGeometry.Snap(world.Y), NodePosition.MaxCoordinate))
        : new(Math.Clamp(world.X, 0, NodePosition.MaxCoordinate), Math.Clamp(world.Y, 0, NodePosition.MaxCoordinate));
    private NodePosition Position(string id) => dragOrigins.TryGetValue(id, out var origin) ? new(origin.X + dragOffset.X, origin.Y + dragOffset.Y) : positions[id];
    /// <summary>The element's footprint in metres, at its current (possibly dragged) position.</summary>
    private Rect Footprint(string id)
    {
        var (width, height) = PlantGeometry.Footprint(nodes[id]);
        var centre = Position(id);
        return new Rect(centre.X - width / 2, centre.Y - height / 2, width, height);
    }

    private string? Hit(Point screen)
    {
        if (Project is null || screen.X < RulerSize || screen.Y < RulerSize) return null;
        var p = World(screen);
        // Small elements stay clickable when zoomed out: at least 10 px around the centre.
        var slack = Math.Max(0, 5 / Scale);
        for (var i = Project.Network.Nodes.Count - 1; i >= 0; i--)
        {
            var id = Project.Network.Nodes[i].Id; var rect = Footprint(id);
            rect.Inflate(slack, slack);
            if (rect.Contains(p)) return id;
        }
        return null;
    }

    private static readonly Brush NightPaper = Brush("#172732"), NightInk = Brush("#E2EFF4"), NightMuted = Brush("#B6CCD7");
    private static readonly Pen NightMinor = Stroke(Brush("#213644"), 1), NightMajor = Stroke(Brush("#354D5B"), 1),
        NightLink = Stroke(NightMuted, 1.6), NightDimension = Stroke(Brush("#58E1CD"), 1.2);
    internal bool DarkCanvas { get; set; }
    private bool Night => DarkCanvas && Project?.Plan is null;
    internal bool ShowGrid { get; set; } = true;

    private (Size Size, Vector Pan, double Scale, bool Night, bool Grid, double Dpi, CultureInfo Culture) _frameKey;
    private DrawingGroup? _gridDrawing, _rulerDrawing, _scaleDrawing;

    private void PrepareFrame(double minor, double major)
    {
        var key = (RenderSize, pan, Scale, Night, ShowGrid, VisualTreeHelper.GetDpi(this).PixelsPerDip, CultureInfo.CurrentCulture);
        // When the camera moves the next frame will need different ticks.
        // Only build reusable layers after two renders at the same scale and origin.
        if (key != _frameKey)
        {
            _frameKey = key;
            _gridDrawing = _rulerDrawing = _scaleDrawing = null;
            return;
        }
        if (_rulerDrawing != null) return;
        _gridDrawing = ShowGrid ? FreezeLayer(dc => DrawGrid(dc, minor, major)) : null;
        _rulerDrawing = FreezeLayer(dc => DrawRulers(dc, minor, major));
        _scaleDrawing = FreezeLayer(DrawScaleBar);

        static DrawingGroup FreezeLayer(Action<DrawingContext> draw)
        {
            var layer = new DrawingGroup();
            using (var context = layer.Open()) draw(context);
            layer.Freeze();
            return layer;
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        var area = new Rect(RenderSize);
        dc.DrawRectangle(Night ? NightPaper : Paper, null, area);
        dc.PushClip(new RectangleGeometry(new Rect(RulerSize, RulerSize, Math.Max(0, ActualWidth - RulerSize), Math.Max(0, ActualHeight - RulerSize))));
        var (minor, major) = GridSteps();
        DrawPlanBackground(dc);
        PrepareFrame(minor, major);
        if (_gridDrawing != null) dc.DrawDrawing(_gridDrawing);
        else if (ShowGrid) DrawGrid(dc, minor, major);
        DrawPlanAnnotations(dc);
        if (Project is null || Project.Network.Nodes.Count == 0 && Project.Plan is null)
            dc.DrawText(Text("Usa «+ Objeto» en Construir para agregar elementos.", 14, false, Night ? NightMuted : Muted), new Point(RulerSize + 24, RulerSize + 24));
        else if (positions.Count != 0) DrawPlant(dc);
        DrawPlanMeasurement(dc);
        DrawIndicators(dc);
        if (selectingArea) dc.DrawRectangle(SelectionFill, FocusBorder, new Rect(pressed, pointer));
        if (_scaleDrawing != null) dc.DrawDrawing(_scaleDrawing);
        else DrawScaleBar(dc);
        dc.Pop();
        if (_rulerDrawing != null) dc.DrawDrawing(_rulerDrawing);
        else DrawRulers(dc, minor, major);
        if (IsKeyboardFocused) dc.DrawRectangle(null, FocusBorder, new Rect(.5, .5, Math.Max(0, ActualWidth - 1), Math.Max(0, ActualHeight - 1)));
    }

    /// <summary>Grid and ruler steps in metres: the finest of 1, 5, 10, 50… that stays at least 8 px apart.</summary>
    private (double Minor, double Major) GridSteps()
    {
        double[] steps = [0.5, 1, 5, 10, 50, 100, 500, 1000, 5000, 10000];
        var minor = steps.FirstOrDefault(step => step * Scale >= 8, 10000);
        var major = minor == 0.5 ? 5 : minor * 5;
        if (minor == 0.5 && Scale < 30) minor = 1;
        return (minor, major);
    }

    private void DrawGrid(DrawingContext dc, double minor, double major)
    {
        var majorPen = Night ? NightMajor : MajorGrid;
        var minorPen = Night ? NightMinor : MinorGrid;
        var start = World(new Point(RulerSize, RulerSize)); var end = World(new Point(ActualWidth, ActualHeight));
        for (var x = Math.Floor(start.X / minor) * minor; x <= end.X; x += minor)
        {
            var sx = Math.Round(Screen(x, 0).X) + .5;
            dc.DrawLine(IsMultiple(x, major) ? majorPen : minorPen, new Point(sx, RulerSize), new Point(sx, ActualHeight));
        }
        for (var y = Math.Floor(start.Y / minor) * minor; y <= end.Y; y += minor)
        {
            var sy = Math.Round(Screen(0, y).Y) + .5;
            dc.DrawLine(IsMultiple(y, major) ? majorPen : minorPen, new Point(RulerSize, sy), new Point(ActualWidth, sy));
        }
    }

    private static bool IsMultiple(double value, double step) => Math.Abs(value / step - Math.Round(value / step)) < 1e-6;

    private void DrawRulers(DrawingContext dc, double minor, double major)
    {
        dc.DrawRectangle(RulerFill, null, new Rect(0, 0, ActualWidth, RulerSize));
        dc.DrawRectangle(RulerFill, null, new Rect(0, 0, RulerSize, ActualHeight));
        dc.DrawLine(RulerEdge, new Point(RulerSize, RulerSize - .5), new Point(ActualWidth, RulerSize - .5));
        dc.DrawLine(RulerEdge, new Point(RulerSize - .5, RulerSize), new Point(RulerSize - .5, ActualHeight));
        var start = World(new Point(RulerSize, RulerSize)); var end = World(new Point(ActualWidth, ActualHeight));
        for (var x = Math.Max(0, Math.Floor(start.X / minor) * minor); x <= end.X; x += minor)
        {
            var sx = Math.Round(Screen(x, 0).X) + .5;
            if (sx < RulerSize) continue;
            var labelled = IsMultiple(x, major);
            dc.DrawLine(labelled ? MajorTick : MinorTick, new Point(sx, labelled ? 7 : 16), new Point(sx, RulerSize));
            if (labelled) dc.DrawText(Text($"{Metres(x)} m", 10, false, Muted), new Point(sx + 3, 3));
        }
        for (var y = Math.Max(0, Math.Floor(start.Y / minor) * minor); y <= end.Y; y += minor)
        {
            var sy = Math.Round(Screen(0, y).Y) + .5;
            if (sy < RulerSize) continue;
            var labelled = IsMultiple(y, major);
            dc.DrawLine(labelled ? MajorTick : MinorTick, new Point(labelled ? 7 : 16, sy), new Point(RulerSize, sy));
            if (labelled) dc.DrawText(Text(Metres(y), 9, false, Muted), new Point(2, sy + 2));
        }
        dc.DrawRectangle(RulerFill, null, new Rect(0, 0, RulerSize, RulerSize));
    }

    private void DrawScaleBar(DrawingContext dc)
    {
        double[] lengths = [0.5, 1, 2, 5, 10, 20, 50, 100, 200, 500, 1000, 2000, 5000];
        var length = lengths.FirstOrDefault(value => value * Scale >= 60, lengths[^1]);
        var bar = length * Scale;
        var label = Text($"{Metres(length)} m · zoom {zoom:P0}", 11, false, Muted);
        var box = new Rect(ActualWidth - bar - label.Width - 42, ActualHeight - 38, bar + label.Width + 30, 26);
        dc.DrawRoundedRectangle(White, RulerEdge, box, 4, 4);
        var y = box.Top + 15; var x = box.Left + 10;
        dc.DrawLine(ScaleInk, new Point(x, y), new Point(x + bar, y));
        dc.DrawLine(ScaleInk, new Point(x, y - 5), new Point(x, y));
        dc.DrawLine(ScaleInk, new Point(x + bar, y - 5), new Point(x + bar, y));
        dc.DrawText(label, new Point(x + bar + 10, box.Top + 5));
    }

    private void DrawPlant(DrawingContext dc)
    {
        var view = new Rect(RulerSize, RulerSize, ActualWidth, ActualHeight);
        var showText = Scale >= 6;
        var aisles = Project!.Network.Nodes.Any(node => node is WaypointNodeDefinition);
        if (aisles) DrawAisles(dc, view, showText && Snapshot is null);
        foreach (var node in Project.Network.Nodes)
            if (node is not WaypointNodeDefinition)
                foreach (var route in node.Routing.Routes)
                    if (nodes.ContainsKey(route.TargetId))
                    {
                        var carried = node.Routing.TransporterId is not null;
                        var ends = RouteEnds(node.Id, route.TargetId);
                        DrawLink(dc, ends.From, ends.To, view, highlightedConnection == (node.Id, route.TargetId) ? RouteHighlight : carried ? TransportLink : Night ? NightLink : Link, arrow: true);
                        // With aisles a trip is longer than the straight line, so that distance would mislead.
                        if (carried && showText && !aisles) DrawDistance(dc, node.Id, route.TargetId, view);
                    }
        foreach (var node in Project.Network.Nodes)
            if (node is ProcessorNodeDefinition machine)
            {
                var primary = machine.Processor.Operators?.PoolId;
                if (primary is not null && nodes.ContainsKey(primary))
                    DrawLink(dc, Screen(Footprint(primary)), Screen(Footprint(node.Id)), view, OperatorLink, arrow: false);
                if (machine.Processor.Stages.Count == 0) continue;
                foreach (var pool in machine.Processor.Stages.Select(s => s.Team?.PoolId).Distinct())
                    if (pool is not null && pool != primary && nodes.ContainsKey(pool))
                        DrawLink(dc, Screen(Footprint(pool)), Screen(Footprint(node.Id)), view, OperatorLink, arrow: false);
            }
        foreach (var node in Project.Network.Nodes)
            if (node switch { AcquireNodeDefinition take => take.Acquire.ResourceId, ReleaseNodeDefinition give => give.Release.ResourceId, _ => null } is { } resource
                && nodes.ContainsKey(resource))
                DrawLink(dc, Screen(Footprint(resource)), Screen(Footprint(node.Id)), view, ResourceLink, arrow: false);
        if (connectionOrigin is { } origin && nodes.ContainsKey(origin))
        {
            var from = Screen(Footprint(origin));
            DrawLink(dc, from, new Rect(pointer, new Size(0, 0)), view, RoutePreview, arrow: false);
        }
        foreach (var node in Project.Network.Nodes)
        {
            var rect = Screen(Footprint(node.Id));
            if (!view.IntersectsWith(Inflated(rect, 160, 24))) continue;
            var kind = NodeKinds.Of(node);
            var selected = SelectedNodeIds?.Contains(node.Id) == true || node.Id == SelectedNodeId || node.Id == connectionOrigin;
            if (Snapshot is not null || Motion is not null || selected || dragOrigins.ContainsKey(node.Id))
            {
                DrawNode(dc, node, kind, rect, selected, showText);
                continue;
            }
            if (!planDrawings.TryGetValue(node.Id, out var entry) || !ReferenceEquals(entry.Node, node)
                || entry.Night != Night || entry.Scale != Scale)
            {
                var drawing = new DrawingGroup();
                using (var layer = drawing.Open()) DrawNode(layer, node, kind, rect, false, showText);
                drawing.Freeze();
                planDrawings[node.Id] = entry = new(node, rect, Night, Scale, drawing);
                PlanDrawingCount++;
            }
            // The drawing is in screen coordinates. Panning changes only its origin.
            var delta = rect.TopLeft - entry.Bounds.TopLeft;
            if (delta != default) dc.PushTransform(new TranslateTransform(delta.X, delta.Y));
            dc.DrawDrawing(entry.Drawing);
            if (delta != default) dc.Pop();
        }
        if (showText && (SelectedNodeId is not null || highlightedConnection.HasValue || connectionOrigin is not null))
            DrawPorts(dc, view);
        if (Snapshot is not null && Motion is { } motion)
            foreach (var vehicle in motion.Vehicles)
                if (nodes.ContainsKey(vehicle.PoolId)) DrawVehicle(dc, vehicle, view);
        if (Snapshot is not null && Motion is { } people)
            foreach (var person in people.Operators)
                if (nodes.ContainsKey(person.PoolId)) DrawOperator(dc, person, view);
        if (ShowDimensions && showText && SelectedNodeId is { } selectedId && nodes.ContainsKey(selectedId) && (SelectedNodeIds is null || SelectedNodeIds.Count <= 1) && dragOrigins.Count == 0)
            DrawDimensions(dc, selectedId);
    }

    /// <summary>Each aisle stretch as a 1 m grey band between its waypoints, with its length while building.</summary>
    private void DrawAisles(DrawingContext dc, Rect view, bool lengths)
    {
        var band = new Pen(AisleFill, Math.Max(3, Scale)) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        band.Freeze();
        var exclusiveBand = new Pen(ExclusiveAisleFill, band.Thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        exclusiveBand.Freeze();
        foreach (var node in Project!.Network.Nodes)
        {
            if (node is not WaypointNodeDefinition) continue;
            foreach (var route in node.Routing.Routes)
            {
                if (!nodes.ContainsKey(route.TargetId)) continue;
                var (a, b) = (Position(node.Id), Position(route.TargetId));
                var (start, end) = (Screen(a.X, a.Y), Screen(b.X, b.Y));
                var bounds = new Rect(start, end);
                bounds.Inflate(band.Thickness, band.Thickness);
                if (!view.IntersectsWith(bounds)) continue;
                dc.DrawLine(route.Exclusive ? exclusiveBand : band, start, end);
                var direction = end - start;
                if (route.OneWay && direction.Length >= 25)
                {
                    var tip = start + direction * .72;
                    direction.Normalize();
                    var back = tip - direction * 7;
                    var wing = new Vector(-direction.Y, direction.X) * 3;
                    dc.DrawLine(Link, back + wing, tip);
                    dc.DrawLine(Link, back - wing, tip);
                }
                if (!lengths) continue;
                var middle = new Point((start.X + end.X) / 2, (start.Y + end.Y) / 2);
                if (!view.Contains(middle) || (end - start).Length < 60) continue;
                var text = Text($"{new PlantPoint(a.X, a.Y).DistanceTo(new PlantPoint(b.X, b.Y)):0.0} m", 10, false, Muted);
                var box = new Rect(middle.X - text.Width / 2 - 4, middle.Y - text.Height / 2, text.Width + 8, text.Height);
                dc.DrawRoundedRectangle(White, null, box, 3, 3);
                dc.DrawText(text, new Point(box.Left + 4, box.Top));
            }
        }
    }

    /// <summary>Distance a transporter covers between the two centres, written at the middle of the connection.</summary>
    private void DrawDistance(DrawingContext dc, string from, string to, Rect view)
    {
        var a = Position(from); var b = Position(to);
        var metres = new PlantPoint(a.X, a.Y).DistanceTo(new PlantPoint(b.X, b.Y));
        var middle = Screen((a.X + b.X) / 2, (a.Y + b.Y) / 2);
        if (!view.Contains(middle)) return;
        var text = Text($"{metres:0.0} m", 10, true, Roles[6]);
        var box = new Rect(middle.X - text.Width / 2 - 5, middle.Y - text.Height / 2 - 1, text.Width + 10, text.Height + 2);
        dc.DrawRoundedRectangle(White, null, box, 3, 3);
        dc.DrawText(text, new Point(box.Left + 5, box.Top + 1));
    }

    private static Rect Inflated(Rect rect, double x, double y) { rect.Inflate(x, y); return rect; }

    /// <summary>A transport vehicle where it is now, 1,2 × 0,8 m, with its parts (up to three drawn) when loaded.</summary>
    private void DrawVehicle(DrawingContext dc, VehicleMotion vehicle, Rect view)
    {
        var centre = Screen(vehicle.Position.X, vehicle.Position.Y);
        var (width, height) = (Math.Max(9, 1.2 * Scale), Math.Max(6, 0.8 * Scale));
        var body = new Rect(centre.X - width / 2, centre.Y - height / 2, width, height);
        if (!view.IntersectsWith(body)) return;
        dc.DrawRoundedRectangle(Roles[6], VehicleEdge, body, 2, 2);
        if (!vehicle.Loaded) return;
        var shown = Math.Min(vehicle.Load, 3);
        var size = Math.Min(height * .6, (width - 2) / shown * .75);
        var gap = (width - shown * size) / (shown + 1);
        var types = cargoTypes.GetValueOrDefault((vehicle.PoolId, vehicle.Vehicle));
        for (var i = 0; i < shown; i++)
            dc.DrawRoundedRectangle(PartBrush(types, i), null, new Rect(body.Left + gap + i * (size + gap), centre.Y - size / 2, size, size), 1.5, 1.5);
    }

    /// <summary>
    /// A rack seen from above: one column per bay and one row per level, the highest level on top.
    /// Stored parts fill it bay by bay from the bottom level; parts still serving their minimum stay are paler.
    /// False when the cells would be too small to tell apart (the symbol is drawn instead).
    /// </summary>
    private bool DrawRack(DrawingContext dc, StorageNodeDefinition rack, Rect rect)
    {
        var inner = new Rect(rect.Left + 3, rect.Top + 5, Math.Max(0, rect.Width - 6), Math.Max(0, rect.Height - 8));
        var (bays, levels) = (rack.Storage.Bays, rack.Storage.Levels);
        var (cellWidth, cellHeight) = (inner.Width / bays, inner.Height / levels);
        if (cellWidth < 4 || cellHeight < 3) return false;
        for (var bay = 1; bay < bays; bay++) dc.DrawLine(Roller, new Point(inner.Left + bay * cellWidth, inner.Top), new Point(inner.Left + bay * cellWidth, inner.Bottom));
        for (var level = 1; level < levels; level++) dc.DrawLine(Roller, new Point(inner.Left, inner.Top + level * cellHeight), new Point(inner.Right, inner.Top + level * cellHeight));
        if (Snapshot is null || !states.TryGetValue(rack.Id, out var state)) return true;
        var (stored, ready) = (Math.Min(state.Content, rack.Storage.Capacity), Math.Min(state.ReadyCount, state.Content));
        var inset = Math.Min(cellWidth, cellHeight) * .18;
        if (storedParts.TryGetValue(rack.Id, out var occupied))
        {
            foreach (var item in occupied)
                DrawCell(item.Bay - 1, item.Level - 1, item.IsReady ? partBrushes.GetValueOrDefault(item.Type) ?? Item : Staying);
        }
        else
        {
            for (var i = 0; i < stored; i++) DrawCell(i / levels, i % levels, i < ready ? Item : Staying);
        }
        return true;

        void DrawCell(int bay, int level, Brush fill)
        {
            var cell = new Rect(inner.Left + bay * cellWidth + inset, inner.Bottom - (level + 1) * cellHeight + inset,
                Math.Max(1, cellWidth - 2 * inset), Math.Max(1, cellHeight - 2 * inset));
            dc.DrawRoundedRectangle(fill, null, cell, 1, 1);
        }
    }

    /// <summary>
    /// An operator of a walking group: a 0,6 m disc in the operators' colour. Drawn 1,6 m to the left of
    /// where it is (beside the machine it works at, not over its symbol), staggered so several show apart.
    /// </summary>
    private void DrawOperator(DrawingContext dc, OperatorMotion person, Rect view)
    {
        var centre = Screen(person.Position.X - 1.6, person.Position.Y + (person.Operator % 3 - 1) * 0.7);
        var radius = Math.Max(4, 0.3 * Scale);
        if (!view.Contains(centre)) return;
        dc.DrawEllipse(Roles[4], VehicleEdge, centre, radius, radius);
    }

    /// <summary>The colour of the type of the <paramref name="index"/>-th part listed, or the usual part colour.</summary>
    private Brush PartBrush(IReadOnlyList<int>? types, int index) =>
        types is not null && index < types.Count && partBrushes.TryGetValue(types[index], out var brush) ? brush : Item;

    /// <summary>Parts waiting in a queue as small squares along the bottom of the box, as many as fit, the front first.</summary>
    private double WaitingSize => Math.Clamp(0.3 * Scale, 3, 9);

    private void DrawWaiting(DrawingContext dc, Rect rect, int count, IReadOnlyList<int>? types)
    {
        var size = WaitingSize;
        var fit = (int)((rect.Width - 6) / (size + 2));
        for (var i = 0; i < Math.Min(count, fit); i++)
            dc.DrawRoundedRectangle(PartBrush(types, i), null, new Rect(rect.Left + 4 + i * (size + 2), rect.Bottom - size - 4, size, size), 1, 1);
    }

    // At most one drawing per station. Selection and live state always bypass the static layer.
    private sealed record PlanDrawing(FlowNodeDefinition Node, Rect Bounds, bool Night, double Scale, DrawingGroup Drawing);
    private readonly Dictionary<string, PlanDrawing> planDrawings = new(StringComparer.Ordinal);
    internal long PlanDrawingCount { get; private set; }

    private void DrawNode(DrawingContext dc, FlowNodeDefinition node, FlowNodeKind kind, Rect rect, bool selected, bool showText)
    {
        DrawElement(dc, node, kind, rect, selected);
        if (!showText) return;
        if (node is WaypointNodeDefinition)
        {
            // Only its name, while building: a waypoint has nothing to report.
            if (Snapshot is null || selected) dc.DrawText(Text(node.Id, 10, false, Night ? NightMuted : Muted), new Point(rect.Right + 3, rect.Top - 12));
            return;
        }
        dc.DrawText(Text(node.Id, 12, true, Night ? NightInk : Ink), new Point(rect.Left, rect.Top - 18));
        var status = Status(node, kind, states.TryGetValue(node.Id, out var state) ? state : null,
            work.TryGetValue(node.Id, out var active) && active.Count != 0 ? active[0] : null);
        dc.DrawText(Text($"{MachineCatalog.Name(node)} · {status}", 11, false, Night ? NightMuted : Muted), new Point(rect.Left, rect.Bottom + 4));
    }

    private void DrawElement(DrawingContext dc, FlowNodeDefinition node, FlowNodeKind kind, Rect rect, bool selected)
    {
        var border = selected ? Selection : Border;
        if (node is WaypointNodeDefinition)
        {
            // A dot on the aisle, half a metre across, with a ring when selected.
            var centre = Centre(rect);
            var radius = Math.Max(3.5, rect.Width / 4);
            if (selected) dc.DrawEllipse(SelectionFill, Selection, centre, radius + 4, radius + 4);
            dc.DrawEllipse(Roles[(int)kind], VehicleEdge, centre, radius, radius);
            return;
        }
        if (node is ConveyorNodeDefinition belt)
        {
            dc.DrawRoundedRectangle(BeltFill, border, rect, 3, 3);
            var rollerStep = 0.5 * Scale;
            if (rollerStep >= 4)
                for (var x = rect.Left + rollerStep; x < rect.Right - 1; x += rollerStep)
                    dc.DrawLine(Roller, new Point(x, rect.Top + 3), new Point(x, rect.Bottom - 3));
            if (!belt.Conveyor.Checkpoints.IsDefaultOrEmpty && rect.Height >= 10)
                foreach (var point in belt.Conveyor.Checkpoints)
                {
                    var x = rect.Left + point.Position * Scale;
                    if (point.Dwell > 0)
                        dc.DrawRectangle(Setup, null, new Rect(x - 3, rect.Top + 1, 6, 5));
                    else dc.DrawEllipse(Item, null, new Point(x, rect.Top + 3), 2, 2);
                }
            if (beltParts.TryGetValue(node.Id, out var parts) && Snapshot is not null && rect.Height >= 8)
            {
                // Each part at its position on the belt, its front edge at the position.
                var size = Math.Min(rect.Height * .6, belt.Conveyor.Spacing * Scale * .7);
                var types = beltTypes.GetValueOrDefault(node.Id);
                for (var i = 0; i < parts.Count; i++)
                {
                    var x = Math.Clamp(rect.Left + parts[i] * Scale - size, rect.Left + 1, Math.Max(rect.Left + 1, rect.Right - size - 1));
                    dc.DrawRoundedRectangle(PartBrush(types, i), null, new Rect(x, rect.Top + (rect.Height - size) / 2, size, size), 2, 2);
                }
            }
            else if (states.TryGetValue(node.Id, out var state) && state.Content > 0 && rect.Height >= 8)
            {
                // Parts drawn packed from the end of the belt: what the run left on it.
                var size = Math.Min(rect.Height * .6, belt.Conveyor.Spacing * Scale * .7);
                var step = belt.Conveyor.Spacing * Scale;
                for (var i = 0; i < Math.Min(state.Content, belt.Conveyor.Capacity); i++)
                {
                    var x = rect.Right - step * i - size - Math.Max(2, (step - size) / 2);
                    if (x < rect.Left) break;
                    dc.DrawRoundedRectangle(Item, null, new Rect(x, rect.Top + (rect.Height - size) / 2, size, size), 2, 2);
                }
            }
            return;
        }
        var offShift = Snapshot is not null && kind is FlowNodeKind.Processor or FlowNodeKind.Source && states.TryGetValue(node.Id, out var shift) && shift.IsOffShift;
        dc.DrawRoundedRectangle(offShift ? OffShiftFill : White, border, rect, 4, 4);
        if (rect.Height >= 10) dc.DrawRectangle(Roles[(int)kind], null, new Rect(rect.Left + 1, rect.Top + 1, Math.Max(0, rect.Width - 2), 3));
        if (node is StorageNodeDefinition rack && DrawRack(dc, rack, rect)) return;
        var waiting = Snapshot is not null && rect.Height >= 16 && ShowsWaiting(kind) && states.TryGetValue(node.Id, out var line) && line.Content > 0 ? line.Content : 0;
        if (rect.Width >= 22 && rect.Height >= 22)
        {
            // Over the row of waiting parts, so a small block keeps its symbol clear of them.
            var room = waiting > 0 ? rect.Height - WaitingSize - 6 : rect.Height;
            var size = Math.Min(22, Math.Min(rect.Width * .45, room * (waiting > 0 ? .7 : .45)));
            if (MachineCatalog.Of(node) is var preset && preset != MachinePreset.Simple)
            {
                var icon = Text(MachineCatalog.Describe(preset).Icon, Math.Max(8, size), true, Ink);
                dc.DrawText(icon, new Point(rect.Left + (rect.Width - icon.Width) / 2, rect.Top + (room - icon.Height) / 2 + 1));
            }
            else DrawGlyph(dc, kind, new Point(rect.Left + rect.Width / 2, rect.Top + room / 2 + 1), size);
        }
        if (Snapshot is null || rect.Height < 16) return;
        if (waiting > 0) DrawWaiting(dc, rect, waiting, waitingTypes.GetValueOrDefault(node.Id));
        if (work.TryGetValue(node.Id, out var places))
        {
            // Work under way: a bar along the bottom per place (up to four), amber while preparing; it stands
            // still while the machine is stopped.
            var shown = Math.Min(places.Count, (int)Math.Max(1, (rect.Height - 20) / 4));
            shown = Math.Min(shown, 4);
            for (var i = 0; i < shown; i++)
            {
                var progress = places[i];
                var track = new Rect(rect.Left + 4, rect.Bottom - 7 - i * 4, rect.Width - 8, places.Count == 1 ? 3 : 2.5);
                dc.DrawRectangle(BeltFill, null, track);
                dc.DrawRectangle(progress.SettingUp ? Setup : Roles[(int)kind], null, new Rect(track.Left, track.Top, track.Width * progress.Progress, track.Height));
            }
        }
    }

    /// <summary>Queues and logic blocks show their waiting parts as squares; a resource holds units, not parts.</summary>
    private static bool ShowsWaiting(FlowNodeKind kind) => kind is FlowNodeKind.Queue or FlowNodeKind.Assign or FlowNodeKind.Wait
        or FlowNodeKind.Acquire or FlowNodeKind.Release or FlowNodeKind.Synchronize;

    /// <summary>The element's symbol, the same in the list of elements and on the plant.</summary>
    internal static void DrawGlyph(DrawingContext dc, FlowNodeKind kind, Point centre, double size)
    {
        var pen = Stroke(Roles[(int)kind], Math.Max(1.4, size / 9));
        var s = size / 18; Point P(double x, double y) => new(centre.X + (x - 9) * s, centre.Y + (y - 9) * s);
        switch (kind)
        {
            case FlowNodeKind.Source:
                dc.DrawEllipse(null, pen, centre, 6 * s, 6 * s);
                dc.DrawLine(pen, P(6, 9), P(12, 9)); dc.DrawLine(pen, P(9, 6), P(9, 12)); break;
            case FlowNodeKind.Queue:
                dc.DrawRectangle(null, pen, new Rect(P(2, 5), P(16, 13)));
                dc.DrawLine(pen, P(7, 5), P(7, 13)); dc.DrawLine(pen, P(11, 5), P(11, 13)); break;
            case FlowNodeKind.Processor:
                dc.DrawRoundedRectangle(null, pen, new Rect(P(3, 3), P(15, 15)), 2 * s, 2 * s);
                dc.DrawEllipse(Roles[(int)kind], null, centre, 2.5 * s, 2.5 * s); break;
            case FlowNodeKind.Sink:
                var funnel = new StreamGeometry();
                using (var ctx = funnel.Open()) { ctx.BeginFigure(P(3, 4), false, true); ctx.LineTo(P(15, 4), true, true); ctx.LineTo(P(11, 10), true, true); ctx.LineTo(P(11, 15), true, true); ctx.LineTo(P(7, 15), true, true); ctx.LineTo(P(7, 10), true, true); }
                funnel.Freeze(); dc.DrawGeometry(null, pen, funnel); break;
            case FlowNodeKind.Operators:
                dc.DrawEllipse(null, pen, P(9, 5.5), 3 * s, 3 * s);
                var body = new StreamGeometry();
                using (var ctx = body.Open()) { ctx.BeginFigure(P(3, 16), false, false); ctx.ArcTo(P(15, 16), new Size(6 * s, 6 * s), 0, false, SweepDirection.Clockwise, true, true); }
                body.Freeze(); dc.DrawGeometry(null, pen, body); break;
            case FlowNodeKind.Conveyor:
                dc.DrawRoundedRectangle(null, pen, new Rect(P(1, 6), P(17, 12)), 3 * s, 3 * s);
                dc.DrawEllipse(Roles[(int)kind], null, P(5, 9), 1.2 * s, 1.2 * s); dc.DrawEllipse(Roles[(int)kind], null, P(13, 9), 1.2 * s, 1.2 * s); break;
            case FlowNodeKind.Waypoint:
                // Two aisle stretches meeting at a point.
                dc.DrawLine(pen, P(2, 13), P(9, 8)); dc.DrawLine(pen, P(9, 8), P(16, 11));
                dc.DrawEllipse(Roles[(int)kind], null, P(9, 8), 2.6 * s, 2.6 * s); break;
            case FlowNodeKind.Storage:
                // Shelving: a frame, two shelves and a divider.
                dc.DrawRectangle(null, pen, new Rect(P(2, 2), P(16, 16)));
                dc.DrawLine(pen, P(2, 7), P(16, 7)); dc.DrawLine(pen, P(2, 11.5), P(16, 11.5)); dc.DrawLine(pen, P(9, 2), P(9, 16)); break;
            case FlowNodeKind.Transporters:
                // A cart: load platform, mast and two wheels.
                dc.DrawRectangle(null, pen, new Rect(P(2, 7), P(13, 12)));
                dc.DrawLine(pen, P(13, 4), P(13, 12)); dc.DrawLine(pen, P(13, 12), P(17, 12));
                dc.DrawEllipse(Roles[(int)kind], null, P(5, 14.5), 1.6 * s, 1.6 * s); dc.DrawEllipse(Roles[(int)kind], null, P(12, 14.5), 1.6 * s, 1.6 * s); break;
            case FlowNodeKind.Assign:
                // A label tied to the part.
                dc.DrawGeometry(null, pen, Outline(P(2, 5), P(12, 5), P(16, 9), P(12, 13), P(2, 13)));
                dc.DrawEllipse(Roles[(int)kind], null, P(5.5, 9), 1.3 * s, 1.3 * s); break;
            case FlowNodeKind.Wait:
                // An hourglass.
                dc.DrawGeometry(null, pen, Outline(P(4, 3), P(14, 3), P(4, 15), P(14, 15))); break;
            case FlowNodeKind.Acquire:
                // An arrow into a unit.
                dc.DrawEllipse(null, pen, P(12, 9), 4 * s, 4 * s);
                dc.DrawLine(pen, P(1, 9), P(7, 9)); dc.DrawLine(pen, P(5, 7), P(7, 9)); dc.DrawLine(pen, P(5, 11), P(7, 9)); break;
            case FlowNodeKind.Release:
                // An arrow out of a unit.
                dc.DrawEllipse(null, pen, P(6, 9), 4 * s, 4 * s);
                dc.DrawLine(pen, P(11, 9), P(17, 9)); dc.DrawLine(pen, P(15, 7), P(17, 9)); dc.DrawLine(pen, P(15, 11), P(17, 9)); break;
            case FlowNodeKind.Synchronize:
                // Two inputs meet at a bar and leave as one.
                dc.DrawLine(pen, P(2, 4), P(8, 4)); dc.DrawLine(pen, P(2, 14), P(8, 14)); dc.DrawLine(pen, P(10, 9), P(16, 9));
                dc.DrawRectangle(Roles[(int)kind], null, new Rect(P(8, 2), P(10, 16))); break;
            case FlowNodeKind.Resource:
                // A stack of units, one of them lent.
                dc.DrawEllipse(null, pen, P(5.5, 12.5), 3 * s, 3 * s); dc.DrawEllipse(null, pen, P(12.5, 12.5), 3 * s, 3 * s);
                dc.DrawEllipse(Roles[(int)kind], null, P(9, 5.5), 3 * s, 3 * s); break;
        }
    }

    private static StreamGeometry Outline(params Point[] points)
    {
        var outline = new StreamGeometry();
        using (var ctx = outline.Open())
        {
            ctx.BeginFigure(points[0], false, true);
            foreach (var point in points.Skip(1)) ctx.LineTo(point, true, true);
        }
        outline.Freeze();
        return outline;
    }

    /// <summary>What an element is doing, or how it is set up before a run; the 3D view's card says the same.</summary>
    internal static string Status(FlowNodeDefinition node, FlowNodeKind kind, NodeSnapshot? found, WorkMotion? motion = null)
    {
        if (found is not { } state)
            return node switch
            {
                { ValveClosed: true } => "Válvula cerrada",
                QueueNodeDefinition { Profile: FlowProfile.Tank } tank => $"Capacidad {tank.Queue.Capacity:N0} L",
                { Pull: { } pull } => $"Jala: {NodeKinds.PullName(pull.Rule).ToLower(CultureInfo.CurrentCulture)}",
                OperatorPoolNodeDefinition group => $"{group.Pool.Count:N0} {(group.Pool.Count == 1 ? "operario" : "operarios")}"
                    + (group.Pool.WalkSpeed is { } walk ? $" · caminan a {Metres(walk)} m/s" : ""),
                ConveyorNodeDefinition belt => $"{Metres(belt.Conveyor.Length)} m · {Metres(belt.Conveyor.Speed)} m/s",
                TransporterPoolNodeDefinition fleet => $"{fleet.Fleet.Count:N0} {(fleet.Fleet.Count == 1 ? "vehículo" : "vehículos")} · {Metres(fleet.Fleet.Speed)} m/s"
                    + (fleet.Fleet.Capacity > 1 ? $" · {fleet.Fleet.Capacity:N0} piezas por viaje" : ""),
                StorageNodeDefinition rack => $"{rack.Storage.Bays:N0} × {rack.Storage.Levels:N0} · caben {rack.Storage.Capacity:N0}",
                ProcessorNodeDefinition { Processor: var machine } when machine.Capacity > 1 || machine.Shifts is not null =>
                    "sin ejecutar" + (machine.Capacity > 1 ? $" · {machine.Capacity:N0} a la vez" : "") + (machine.Shifts is not null ? " · por turnos" : ""),
                SourceNodeDefinition { Source.Table: { } table } => "sin ejecutar · por tabla" + (table.Cycle is { } cycle ? $" cada {Metres(cycle / 3600)} h" : ""),
                SourceNodeDefinition { Source.Schedule: not null } => "sin ejecutar · con horario",
                SourceNodeDefinition => "sin ejecutar",
                AssignNodeDefinition { Assign: var assign } => AssignStatus(assign),
                WaitNodeDefinition { Wait: { Rule: WaitRule.Batch } batch } => $"grupos de {batch.Count:N0}",
                WaitNodeDefinition { Wait: var wait } => wait.WatchedId is { Length: > 0 } watched ? $"hasta que «{watched}» tenga menos de {wait.Count:N0}" : "elige qué vigilar",
                AcquireNodeDefinition { Acquire: var take } => take.ResourceId.Length > 0 ? $"toma {take.Units:N0} de «{take.ResourceId}»" : "elige un recurso",
                ReleaseNodeDefinition { Release: var give } => give.ResourceId.Length > 0 ? $"devuelve «{give.ResourceId}»" : "elige un recurso",
                SynchronizeNodeDefinition { Synchronize.MatchAttribute: { } match } => $"empareja por «{match}»",
                SynchronizeNodeDefinition => "una de cada entrada",
                ResourceNodeDefinition { Resource.Count: var units } => $"{units:N0} {(units == 1 ? "unidad" : "unidades")}",
                _ => "sin ejecutar"
            };
        if (node is ProcessorNodeDefinition { IsHandlingStation: true } station && !state.IsDown && !state.IsOffShift
            && motion is { SettingUp: false } task && task.NodeId == node.Id)
            return $"{task.Stage ?? MachineCatalog.FirstPhase(station.Role)} · {task.Progress:P0}";
        return kind switch
        {
            FlowNodeKind.Queue when node is QueueNodeDefinition { Profile: FlowProfile.Tank } tank =>
                $"{state.Content:N0} de {tank.Queue.Capacity:N0} L" + (state.IsFull ? " · lleno" : state.IsBlocked ? " · salida bloqueada" : ""),
            FlowNodeKind.Processor when node.ValveClosed => "Válvula cerrada",
            FlowNodeKind.Processor when node.Profile == FlowProfile.Valve =>
                $"{state.Content:N0} L · " + (state.IsBlocked ? "salida bloqueada" : state.IsProcessing ? "regulando" : "abierta"),
            FlowNodeKind.Conveyor when node.Profile is FlowProfile.Walkway or FlowProfile.Pipe =>
                $"{state.Content:N0} de {((ConveyorNodeDefinition)node).Conveyor.Capacity:N0} {(node.Profile == FlowProfile.Pipe ? "L" : "personas")}" + (state.IsBlocked ? " · salida bloqueada" : ""),
            FlowNodeKind.Source when node.Profile is FlowProfile.People or FlowProfile.Water =>
                $"{state.ReceivedCount:N0} {(node.Profile == FlowProfile.People ? "personas" : "L")}" + (state.IsBlocked ? " · salida bloqueada" : ""),
            FlowNodeKind.Sink => $"{state.ReceivedCount:N0} recibidas",
            FlowNodeKind.Operators => $"ocupados {state.Content:N0} de {((OperatorPoolNodeDefinition)node).Pool.Count:N0}"
                + (((OperatorPoolNodeDefinition)node).Pool.WalkSpeed is not null ? $" · {state.Distance:N0} m caminados" : ""),
            FlowNodeKind.Transporters => FleetStatus((TransporterPoolNodeDefinition)node, state)
                + (((TransporterPoolNodeDefinition)node).Fleet.Capacity > 1 ? $" · {state.CarriedCount:N0} piezas" : ""),
            FlowNodeKind.Storage => StorageStatus((StorageNodeDefinition)node, state),
            FlowNodeKind.Conveyor => $"{(state.IsWaitingTransport ? "esperando transporte" : state.IsFull ? "llena" : state.IsBlocked ? "bloqueada" : state.Content > 0 ? "moviendo" : "vacía")} · {state.Content:N0} de {((ConveyorNodeDefinition)node).Conveyor.Capacity:N0}",
            FlowNodeKind.Source => $"{state.ReceivedCount:N0} creadas"
                + (state.IsWaitingTransport ? " · esperando transporte" : state.Content > 1 ? $" · {state.Content:N0} esperando" : state.IsBlocked ? " · bloqueada" : "")
                + (state.IsOffShift ? " · fuera de horario" : ""),
            FlowNodeKind.Queue when node is QueueNodeDefinition { Queue.ReleaseSize: > 1 and var size } =>
                $"Grupo {state.Content - state.ReadyToLeave}/{size} · {state.ReadyToLeave} listas"
                + (state.BatchDeadline is { } t ? $" · vence a {t:G5} s" : "") + (state.IsBlocked ? " · bloqueada" : ""),
            FlowNodeKind.Processor when state.IsCollecting && node is ProcessorNodeDefinition { Processor.Batch: { } batch } =>
                $"Lote {state.Content}/{batch.Size}" + (state.BatchDeadline is { } due ? $" · vence a {due:G5} s" : ""),
            FlowNodeKind.Queue => $"{state.Content:N0} en espera{(state.IsWaitingTransport ? " · esperando transporte" : state.IsBlocked ? " · bloqueada" : "")}",
            FlowNodeKind.Assign or FlowNodeKind.Release => $"{state.DepartedCount:N0} pasaron"
                + (state.IsWaitingTransport ? " · esperando transporte" : state.Content > 0 ? " · bloqueado" : ""),
            FlowNodeKind.Wait or FlowNodeKind.Acquire or FlowNodeKind.Synchronize => $"{state.Content:N0} esperando"
                + (state.IsWaitingTransport ? " · transporte" : state.IsBlocked ? " · bloqueado" : kind == FlowNodeKind.Acquire && state.IsWaitingCondition ? " unidades" : ""),
            FlowNodeKind.Resource => $"en uso {state.Content:N0} de {((ResourceNodeDefinition)node).Resource.Count:N0}"
                + (state.WaitingRequests > 0 ? $" · {state.WaitingRequests:N0} en espera" : ""),
            _ => $"{(state.IsDown ? "en avería" : state.IsOffShift && !state.IsProcessing && !state.IsSettingUp ? "fuera de turno" : state.IsWaitingOperator ? (state.IsOperatorComing ? "operario en camino" : "esperando operario") : state.IsSettingUp ? "preparando" : state.IsCollecting ? (state.Assembles ? "juntando piezas" : "juntando lote") : state.IsWaitingTransport ? "esperando transporte" : state.IsBlocked ? "bloqueada" : state.IsProcessing ? "procesando" : "libre")} · {state.Content:N0}{(node is ProcessorNodeDefinition { Processor.Capacity: > 1 and var places } ? $" de {places:N0}" : "")}"
        };
    }

    private static string AssignStatus(AssignDefinition assign)
    {
        var changes = assign.Changes?.Count ?? 0;
        var parts = new List<string>();
        if (changes > 0) parts.Add($"{changes:N0} {(changes == 1 ? "cambio" : "cambios")}");
        if (assign.NewType is { } type) parts.Add($"pasa a tipo {type}");
        return parts.Count == 0 ? "sin cambios" : string.Join(" · ", parts);
    }

    private static string FleetStatus(TransporterPoolNodeDefinition fleet, NodeSnapshot state)
    {
        var text = $"ocupados {state.Content:N0} de {fleet.Fleet.Count:N0} · {state.Trips:N0} viajes";
        return state.BatteryPercent is { } percent
            ? $"{text} · batería media {percent:0.#} % · {state.ChargingVehicles:N0} recargando · {state.WaitingForCharger:N0} en espera"
            : text;
    }

    private static string StorageStatus(StorageNodeDefinition rack, NodeSnapshot state)
    {
        var text = $"{state.Content:N0} de {rack.Storage.Capacity:N0}";
        if (rack.Storage.MinimumStay is not null && state.Content > 0) text += $" · {state.ReadyCount:N0} listas";
        return text + (state.IsWaitingTransport ? " · esperando transporte" : state.IsBlocked ? " · bloqueado" : state.IsFull ? " · lleno" : "");
    }

    /// <summary>Straight connection from border to border along the line between the two centres.</summary>
    private static void DrawLink(DrawingContext dc, Rect from, Rect to, Rect view, Pen pen, bool arrow)
    {
        var a = Centre(from); var b = Centre(to);
        if ((b - a).LengthSquared < 1) return;
        var start = Exit(from, a, b); var end = Exit(to, b, a);
        var bounds = new Rect(start, end); bounds.Inflate(8, 8);
        if (!view.IntersectsWith(bounds) || (end - start).Length < 2) return;
        var direction = end - start; direction.Normalize();
        dc.DrawLine(pen, start, arrow ? end - direction * 7 : end);
        if (!arrow) return;
        var normal = new Vector(-direction.Y, direction.X);
        var head = new StreamGeometry();
        using (var ctx = head.Open()) { ctx.BeginFigure(end, true, true); ctx.LineTo(end - direction * 9 + normal * 4, true, false); ctx.LineTo(end - direction * 9 - normal * 4, true, false); }
        head.Freeze(); dc.DrawGeometry(pen.Brush, null, head);
    }

    private static Point Centre(Rect rect) => new(rect.Left + rect.Width / 2, rect.Top + rect.Height / 2);

    /// <summary>Where the segment from the rectangle's centre towards <paramref name="towards"/> leaves the rectangle.</summary>
    private static Point Exit(Rect rect, Point centre, Point towards)
    {
        var d = towards - centre;
        if (rect.Width <= 0 || rect.Height <= 0) return centre;
        var tx = d.X == 0 ? double.PositiveInfinity : rect.Width / 2 / Math.Abs(d.X);
        var ty = d.Y == 0 ? double.PositiveInfinity : rect.Height / 2 / Math.Abs(d.Y);
        return centre + d * Math.Min(1, Math.Min(tx, ty));
    }

    /// <summary>Length of the selected element and free gaps to the elements it is connected to.</summary>
    private void DrawDimensions(DrawingContext dc, string id)
    {
        var node = nodes[id];
        var own = Footprint(id); var rect = Screen(own);
        var y = rect.Top - 30;
        DrawDimension(dc, new Point(rect.Left, y), new Point(rect.Right, y), $"{own.Width:0.0} m", pill: true);
        var neighbours = node.Routing.Routes.Select(route => route.TargetId)
            .Concat(Project!.Network.Nodes.Where(other => other.Routing.Routes.Any(route => route.TargetId == id)).Select(other => other.Id))
            .Where(nodes.ContainsKey).Distinct(StringComparer.Ordinal);
        foreach (var other in neighbours)
        {
            var gap = PlantGeometry.Gap(node, Position(id), nodes[other], Position(other));
            if (gap <= 0) continue;
            var target = Footprint(other); var screenTarget = Screen(target);
            var horizontal = Math.Max(target.Left - own.Right, own.Left - target.Right) >= Math.Max(target.Top - own.Bottom, own.Top - target.Bottom);
            if (horizontal)
            {
                var (left, right) = own.Right <= target.Left ? (rect.Right, screenTarget.Left) : (screenTarget.Right, rect.Left);
                // Below the status line under each element.
                var at = Math.Max(rect.Bottom, screenTarget.Bottom) + 30;
                DrawDimension(dc, new Point(left, at), new Point(right, at), $"{gap:0.0} m", pill: false);
            }
            else
            {
                var (top, bottom) = own.Bottom <= target.Top ? (rect.Bottom, screenTarget.Top) : (screenTarget.Bottom, rect.Top);
                var at = Math.Max(rect.Right, screenTarget.Right) + 24;
                DrawDimension(dc, new Point(at, top), new Point(at, bottom), $"{gap:0.0} m", pill: false);
            }
        }
    }

    private void DrawDimension(DrawingContext dc, Point a, Point b, string label, bool pill)
    {
        if ((b - a).Length < 6) return;
        var along = b - a; along.Normalize(); var tick = new Vector(-along.Y, along.X) * 5;
        var pen = Night ? NightDimension : Dimension;
        dc.DrawLine(pen, a, b); dc.DrawLine(pen, a - tick, a + tick); dc.DrawLine(pen, b - tick, b + tick);
        var middle = a + (b - a) / 2;
        if (pill)
        {
            var text = Text(label, 11, true, White);
            var box = new Rect(middle.X - text.Width / 2 - 8, middle.Y - 9, text.Width + 16, 18);
            dc.DrawRoundedRectangle(Accent, null, box, 9, 9);
            dc.DrawText(text, new Point(box.Left + 8, box.Top + 2));
        }
        else
        {
            var text = Text(label, 11, false, pen.Brush);
            var vertical = Math.Abs(along.Y) > Math.Abs(along.X);
            dc.DrawText(text, vertical ? new Point(middle.X + 6, middle.Y - text.Height / 2) : new Point(middle.X - text.Width / 2, middle.Y + 3));
        }
    }

    private FormattedText Text(string value, double size, bool bold, Brush brush)
    {
        var key = (value, size, bold, brush);
        if (!texts.TryGetValue(key, out var text))
        {
            if (texts.Count > 4000) texts.Clear();
            text = new FormattedText(value, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, bold ? Strong : Normal, size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip)
            { MaxTextWidth = 320, MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis };
            texts[key] = text;
        }
        return text;
    }

    private static string Metres(double value) => value.ToString("0.##", CultureInfo.CurrentCulture);

}
