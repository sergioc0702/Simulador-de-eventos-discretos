using System.Windows.Media.Imaging;
using Simulador.Application;
using Simulador.Application.Analysis;
using Simulador.Desktop.Rendering;
using Simulador.Model;

namespace Simulador.Desktop.ViewModels;

internal sealed partial class MainViewModel
{
    private FlowNodeDefinition? _inspected;
    private string _inspectorPage = "";
    private bool _liveInspector;
    private string _inspectorError = "";
    public string InspectorError { get => _inspectorError; private set => Set(ref _inspectorError, value); }
    public IReadOnlyList<string> InspectorPages { get; private set; } = [];
    public BitmapSource? InspectorPreview => _inspected is null ? null : EquipmentPreview.Get(NodeKinds.Of(_inspected),
        _inspected is ProcessorNodeDefinition machine ? MachineCatalog.Of(machine) : MachinePreset.Simple);
    public bool NoPlantSelection => _selectedIds.Count == 0;
    public string FootprintText => _inspected is null ? "" : Dimensions(_inspected);
    private static string Dimensions(FlowNodeDefinition node)
    {
        var (width, depth) = PlantGeometry.Footprint(node);
        return $"{width:0.##} × {depth:0.##} m";
    }

    private static string PrimaryPage(FlowNodeDefinition? node) => node switch
    {
        null => "",
        SinkNodeDefinition or WaypointNodeDefinition => "Flujo",
        OperatorPoolNodeDefinition or TransporterPoolNodeDefinition or ResourceNodeDefinition => "Recursos",
        AssignNodeDefinition or WaitNodeDefinition or AcquireNodeDefinition or ReleaseNodeDefinition or SynchronizeNodeDefinition => "Lógica",
        _ => "Proceso"
    };

    public bool ShowTimeUnit => _inspected != null && (AdvancedInspector ||
        _inspected is ProcessorNodeDefinition or SourceNodeDefinition or TransporterPoolNodeDefinition);

    private bool _advancedInspector;
    public bool AdvancedInspector
    {
        get => _advancedInspector;
        set
        {
            if (!Set(ref _advancedInspector, value)) return;
            Raise(nameof(ShowTimeUnit));
            if (!value) InspectorPage = PrimaryPage(_inspected);
        }
    }

    public string InspectorPage
    {
        get => _inspectorPage;
        set
        {
            if (!InspectorPages.Contains(value) || !Set(ref _inspectorPage, value)) return;
            RefreshContextMetrics();
        }
    }

    private void ConfigureInspector(FlowNodeDefinition? node)
    {
        var same = node != null && node.Id == _inspected?.Id;
        _inspected = node;
        InspectorError = "";
        var pages = new List<string>();
        if (node != null)
        {
            pages.Add("General");
            if (node is SourceNodeDefinition or ProcessorNodeDefinition or QueueNodeDefinition or StorageNodeDefinition or ConveyorNodeDefinition)
                pages.Add("Proceso");
            if (Inspector.HasRouting || node is SinkNodeDefinition or WaypointNodeDefinition) pages.Add("Flujo");
            if (Inspector.CanUseTransporter || node is OperatorPoolNodeDefinition or TransporterPoolNodeDefinition or ResourceNodeDefinition)
                pages.Add("Recursos");
            if (Inspector.CustomLogic.HasElement) pages.Add("Lógica");
            if (node is not WaypointNodeDefinition) pages.Add("Estadísticas");
        }
        InspectorPages = pages;
        if (!same || !pages.Contains(_inspectorPage))
            _inspectorPage = PrimaryPage(node);
        if (!same) AdvancedInspector = false;
        Raise(nameof(ShowTimeUnit));
        Raise(nameof(NoPlantSelection));
        Raise(nameof(InspectorPages)); Raise(nameof(InspectorPage));
        Raise(nameof(InspectorPreview)); Raise(nameof(FootprintText));
        RefreshContextMetrics();
    }

    internal void ResetInspector()
    {
        if (IsBusy || !Inspector.HasNode) return;
        ReloadInspector();
        RefreshTitle();
        Inform("Se recuperaron las propiedades aplicadas del objeto.");
    }

    public bool LiveInspector
    {
        get => _liveInspector;
        set
        {
            if (!Set(ref _liveInspector, value)) return;
            if (value) { DashboardExpanded = false; DiagnosticsExpanded = false; LiveChartsExpanded = false; }
            RefreshContextMetrics();
        }
    }

    public bool ShowLiveInspector => IsRunMode && LiveInspector;
    public IReadOnlyList<CardReading> ObjectMetrics { get; private set; } = [];
    public IEnumerable<CardReading> MainMetrics => ObjectMetrics.Where(row => !IsExtra(row));
    public IEnumerable<CardReading> ExtraMetrics => ObjectMetrics.Where(IsExtra);
    public bool HasExtraMetrics => ExtraMetrics.Any();
    private static bool IsExtra(CardReading row) => row.Card.Metric is "Rate" or "Interval" or "Mean" or "Blocked";
    public IReadOnlyList<MachineStateSlice> ObjectStates { get; private set; } = [];
    public string ObjectWindow { get; private set; } = "";

    private void RefreshContextMetrics()
    {
        Raise(nameof(ShowLiveInspector));
        if (!ShowLiveInspector && !(IsBuildMode && InspectorPage == "Estadísticas")) return;
        var node = _inspected;
        var data = node is null or WaypointNodeDefinition ? null : _session?.Indicators([node.Id]).FirstOrDefault();
        ObjectWindow = node is null ? "Selecciona un objeto en la planta."
            : node is WaypointNodeDefinition ? "Punto de paso sin mediciones de producción."
            : data == null ? "Sin datos. Avanza la corrida más allá del calentamiento."
            : $"Réplica 1 · {ProjectUnit.Display(data.Seconds)} medidos";
        ObjectMetrics = node == null ? [] : DashboardSettings.Options(node).Select(m =>
        {
            var reading = new CardReading(new(node.Id, m.Key, m.Label));
            reading.Update(data, node.TimeUnit ?? ProjectUnit);
            return reading;
        }).ToArray();
        ObjectStates = data?.States ?? [];
        Raise(nameof(MainMetrics)); Raise(nameof(ExtraMetrics)); Raise(nameof(HasExtraMetrics));
        Raise(nameof(ObjectWindow)); Raise(nameof(ObjectMetrics)); Raise(nameof(ObjectStates));
    }
}
