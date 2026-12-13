using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Simulador.Application;
using Simulador.Model;

namespace Simulador.Desktop.Controls;

public partial class PlantObjectPalette : UserControl
{
    private static readonly PaletteGroup[] Catalog =
    [
        new("Básicos", true,
        [
            new(FlowNodeKind.Source), new(FlowNodeKind.Queue), new(FlowNodeKind.Processor),
            new(FlowNodeKind.Sink)
        ]),
        new("Especializados", true,
        [
            .. MachineCatalog.Presets(FlowNodeKind.Processor).Skip(1).Where(p => p is not (MachinePreset.Valve or MachinePreset.Robot or MachinePreset.Crane or MachinePreset.Elevator)).Select(p => new PaletteEntry(FlowNodeKind.Processor, MachineCatalog.Describe(p).Help, p))
        ]),
        new("Manipulación", true,
        [
            .. new[] { MachinePreset.Robot, MachinePreset.Crane, MachinePreset.Elevator }
                .Select(p => new PaletteEntry(FlowNodeKind.Processor, MachineCatalog.Describe(p).Help, p))
        ]),
        new("Transporte", true,
        [
            new(FlowNodeKind.Conveyor), new(FlowNodeKind.Storage, "Estantería con bahías y niveles")
        ]),
        new("Personas", false,
        [
            .. new[] { MachinePreset.People, MachinePreset.Walkway }
                .Select(p => new PaletteEntry(MachineCatalog.Kind(p), MachineCatalog.Describe(p).Help, p))
        ]),
        new("Fluidos", false,
        [
            .. new[] { MachinePreset.Water, MachinePreset.Tank, MachinePreset.Valve, MachinePreset.Pipe }
                .Select(p => new PaletteEntry(MachineCatalog.Kind(p), MachineCatalog.Describe(p).Help, p))
        ]),
        new("Recursos y pasillos", false,
        [
            new(FlowNodeKind.Operators), new(FlowNodeKind.Transporters),
            new(FlowNodeKind.Waypoint, "Une puntos de paso con «Conectar» para trazar pasillos")
        ]),
        new("Lógica", false,
        [
            new(FlowNodeKind.Assign, "Fija o suma atributos y cambia el tipo de las piezas"),
            new(FlowNodeKind.Wait, "Retiene piezas hasta que hay espacio o las junta en grupos"),
            new(FlowNodeKind.Acquire, "Las piezas esperan unidades de un recurso y se las llevan"),
            new(FlowNodeKind.Release, "Las piezas devuelven las unidades de un recurso"),
            new(FlowNodeKind.Synchronize, "Espera una pieza de cada entrada y las deja salir juntas"),
            new(FlowNodeKind.Resource, "Tarjetas, pallets o útiles que las piezas toman y devuelven")
        ])
    ];

    // Visual regression sheet from the exact entries and frozen bitmaps used by the palette.
    internal static FrameworkElement CatalogSheet()
    {
        var panel = new System.Windows.Controls.Primitives.UniformGrid { Columns = 6, Background = System.Windows.Media.Brushes.AliceBlue };
        foreach (var entry in Catalog.SelectMany(group => group.Entries))
        {
            var content = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            content.Children.Add(new Image { Source = entry.Preview, Height = 120 });
            content.Children.Add(new TextBlock { Text = entry.Label, TextAlignment = TextAlignment.Center,
                FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 0) });
            panel.Children.Add(new Border { Child = content, Background = System.Windows.Media.Brushes.White,
                Margin = new Thickness(4), CornerRadius = new CornerRadius(5) });
        }
        var size = new Size(1320, 188 * Math.Ceiling(panel.Children.Count / 6d));
        panel.Measure(size);
        panel.Arrange(new Rect(size));
        panel.UpdateLayout();
        return panel;
    }

    private PaletteGroup[] _groups = Catalog;
    private Point? _dragStart;

    public PlantObjectPalette()
    {
        InitializeComponent();
        ObjectGroups.ItemsSource = _groups;
    }

    internal event Action<FlowNodeKind, MachinePreset>? AddRequested;

    internal void FocusSearch()
    {
        ObjectsSearch.Focus();
        ObjectsSearch.SelectAll();
    }

    internal void ShowLogic()
    {
        ObjectsSearch.Text = "";
        _groups = Catalog.Select(group => group.Title == "Lógica" ? group with { Expanded = true } : group).ToArray();
        ObjectGroups.ItemsSource = _groups;
    }

    private void SearchChanged(object sender, TextChangedEventArgs e)
    {
        var query = PlantSearch.Terms(ObjectsSearch.Text);
        _groups = query.Length == 0 ? Catalog : Catalog
            .Select(group => group with { Expanded = true, Entries = group.Entries.Where(item => query.All(term => PlantSearch.Matches(item.Label, term) || PlantSearch.Matches(item.Alias, term) || PlantSearch.Matches(group.Title, term))).ToArray() })
            .Where(group => group.Entries.Length != 0)
            .ToArray();
        ObjectGroups.ItemsSource = _groups;
        EmptyObjects.Visibility = _groups.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    internal bool ClearSearch()
    {
        if (ObjectsSearch.Text.Length == 0) return false;
        ObjectsSearch.Clear();
        return true;
    }

    private void SearchKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && ClearSearch()) { e.Handled = true; return; }
        if (e.Key != Key.Enter || _groups.Length == 0 || string.IsNullOrWhiteSpace(ObjectsSearch.Text)) return;
        var entry = _groups[0].Entries[0];
        AddRequested?.Invoke(entry.Kind, entry.Preset);
        e.Handled = true;
    }

    private void AddObject(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: PaletteEntry item }) AddRequested?.Invoke(item.Kind, item.Preset);
    }

    private void BeginDrag(object sender, MouseButtonEventArgs e) => _dragStart = e.GetPosition(this);

    private void DragObject(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _dragStart is not { } start
            || sender is not Button { Tag: PaletteEntry item } button) return;
        var offset = e.GetPosition(this) - start;
        if (Math.Abs(offset.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(offset.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        _dragStart = null;
        DragDrop.DoDragDrop(button, new DataObject(GraphSurface.NodeDragFormat, (item.Kind, item.Preset)), DragDropEffects.Copy);
        e.Handled = true;
    }

    private sealed record PaletteGroup(string Title, bool Expanded, PaletteEntry[] Entries);

    private sealed record PaletteEntry(FlowNodeKind Kind, string? Hint = null, MachinePreset Preset = MachinePreset.Simple)
    {
        public string Label => Preset == MachinePreset.Simple ? NodeKinds.Name(Kind) : MachineCatalog.Describe(Preset).Name;
        public string DisplayName => Label.Length > 14 && Label.Contains(' ')
            ? Label.Replace(" ", "\n", StringComparison.Ordinal) : Label;
        public string Alias => Kind switch
        {
            _ when Preset == MachinePreset.Water => "Agua Water Liquid Fluid Source",
            _ when Preset == MachinePreset.Tank => "Depósito Tank",
            _ when Preset == MachinePreset.Pipe => "Conducto Pipe",
            _ when Preset == MachinePreset.Valve => "Valve",
            _ when Preset == MachinePreset.People => "People Person Pedestrian Source",
            _ when Preset == MachinePreset.Walkway => "Walkway Pasillo",
            FlowNodeKind.Source => "Fuente Source", FlowNodeKind.Queue => "Queue", FlowNodeKind.Sink => "Sink",
            FlowNodeKind.Processor => Preset switch
            {
                MachinePreset.Robot => "Brazo robótico Robot pick and place",
                MachinePreset.Crane => "Grúa pórtico Crane",
                MachinePreset.Elevator => "Ascensor Elevador Elevator Lift",
                MachinePreset.Simple => "Procesador Processor", MachinePreset.Assembly => "Combiner",
                MachinePreset.Split => "Separator", MachinePreset.Stages => "MultiProcessor multietapa",
                _ => Preset.ToString()
            },
            _ => ""
        };
        public System.Windows.Media.Imaging.BitmapSource Preview => Rendering.EquipmentPreview.Get(Kind, Preset);
        public string Description => string.IsNullOrEmpty(Hint) ? Label : $"{Label} · {Hint}";
    }
}
