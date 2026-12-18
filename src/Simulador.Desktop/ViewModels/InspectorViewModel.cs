using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Desktop.Commands;
using Simulador.Model;
using Simulador.Model.Expressions;

namespace Simulador.Desktop.ViewModels;

public sealed record Choice<T>(T Value, string Label);

/// <summary>How a source makes its parts arrive.</summary>
public enum ArrivalMode { Interval, Table, Shared }

public sealed class RouteViewModel : ObservableObject
{
    private string _weight, _type, _condition;
    private int _number;
    private bool _oneWay, _exclusive;
    public bool OneWay { get => _oneWay; set => Set(ref _oneWay, value); }
    public bool Exclusive { get => _exclusive; set => Set(ref _exclusive, value); }
    public RouteViewModel(string targetId, double weight, int? type = null, AttributeCondition? condition = null, string? conditionText = null)
    {
        TargetId = targetId;
        _weight = weight.ToString("R", CultureInfo.InvariantCulture);
        _type = type?.ToString(CultureInfo.InvariantCulture) ?? "";
        _condition = conditionText ?? ConditionText.Format(condition) ?? "";
    }
    public string TargetId { get; }
    public int Number { get => _number; internal set => Set(ref _number, value); }
    public string Weight { get => _weight; set => Set(ref _weight, value); }
    /// <summary>Entity type this route takes with the by-type rule; empty means every other type.</summary>
    public string Type { get => _type; set => Set(ref _type, value); }
    /// <summary>With the by-attribute rule, «peso > 10»; empty is the route taken otherwise.</summary>
    public string Condition
    {
        get => _condition;
        set { if (Set(ref _condition, value)) Raise(nameof(ConditionError)); }
    }

    public string ConditionError
    {
        get
        {
            try { _ = ConditionText.Read(new RouteDefinition(TargetId), Condition, "Condición"); }
            catch (ArgumentException error) { return error.Message; }
            return "";
        }
    }
}

/// <summary>A numeric attribute a source gives its parts: its name, the only type that gets it and its values.</summary>
public sealed class AttributeViewModel : ObservableObject
{
    private string _type;
    public AttributeViewModel(string name, int? type, Action remove)
    {
        Name = name;
        _type = type?.ToString(CultureInfo.InvariantCulture) ?? "";
        RemoveCommand = new RelayCommand(remove);
    }
    public string Name { get; }
    /// <summary>Only parts of this type get it; empty means every part.</summary>
    public string Type { get => _type; set => Set(ref _type, value); }
    public DistributionEditorViewModel Editor { get; } = new(durations: false);
    public ICommand RemoveCommand { get; }
}

/// <summary>A machine's own processing time for one entity type.</summary>
public sealed class TypeTimeViewModel(int type, Action remove)
{
    public int Type { get; } = type;
    public string Label => $"Tipo {Type}";
    public DistributionEditorViewModel Editor { get; } = new(allowExpression: true);
    public ICommand RemoveCommand { get; } = new RelayCommand(remove);
}

public sealed partial class InspectorViewModel : ObservableObject
{
    private FlowNodeDefinition? _node;
    private bool _loading;
    private bool _isDirty;
    private string _firstArrival = "0", _count = "1", _priority = "0", _capacity = "1", _entityTypes = "";
    private string _newTimeType = "2", _typeTimeError = "";
    private string _newAttributeName = "peso", _attributeError = "", _timeAttribute = "";
    private bool _hasTimeAttribute;
    private bool _unlimited = true, _hasBreakdowns, _hasSetup, _hasBatch;
    private string _batchSize = "4", _batchMaxWait = "";
    private bool _hasAssembly, _hasSplit, _hasOperators;
    private string _operatorCount = "1", _operatorsNeeded = "1", _walkSpeed = "1";
    private bool _operatorsWalk, _operatorsReturnHome, _fleetReturnHome;
    private OperatorDispatchMode _operatorDispatch;
    private string? _operatorGroup;
    private string _beltLength = "10", _beltSpeed = "1", _beltSpacing = "1";
    private string _fleetCount = "1", _fleetSpeed = "1", _fleetLoad = "0", _fleetUnload = "0", _fleetCapacity = "1";
    private string _storageBays = "4", _storageLevels = "3";
    private bool _hasMinimumStay;
    private string _machineCapacity = "1", _shiftCycle = "24", _shiftPeriods = DefaultShiftPeriods;
    private bool _hasShifts;
    private Choice<ShiftEnd> _shiftEndChoice;
    private const string DefaultShiftPeriods = "6:00-14:00; 14:00-22:00";
    private Choice<ArrivalMode> _arrivalModeChoice;
    private bool _hasArrivalSchedule, _repeatsTable = true;
    private string _arrivalCycle = "24", _arrivalPeriods = DefaultArrivalPeriods, _arrivalRows = DefaultArrivalRows, _tableCycle = "24";
    private const string DefaultArrivalPeriods = "8:00-17:00";
    private static readonly string DefaultArrivalRows = $"6:00 20{Environment.NewLine}14:00 20";
    private bool _usesTransporter;
    private string? _transporter;
    private Choice<OperatorMode> _operatorModeChoice;
    private IReadOnlyDictionary<string, int> _groupSizes = new Dictionary<string, int>();
    private string _assemblyRecipe = "1:1; 2:4", _assemblyOutput = "3", _splitCount = "2", _splitOutput = "";
    private Choice<SetupMode> _setupModeChoice;
    private Choice<RoutingRule> _routingChoice;
    private Choice<QueueDiscipline> _disciplineChoice;
    private RouteViewModel? _selectedRoute;
    private readonly HashSet<RouteViewModel> _observedRoutes = [];

    public CustomLogicViewModel CustomLogic { get; }

    public InspectorViewModel()
    {
        CustomLogic = new CustomLogicViewModel(MarkDirty);
        _routingChoice = RoutingOptions[0];
        _disciplineChoice = DisciplineOptions[0];
        _setupModeChoice = SetupModeOptions[0];
        _operatorModeChoice = OperatorModeOptions[0];
        _shiftEndChoice = ShiftEndOptions[0];
        _arrivalModeChoice = ArrivalModeOptions[0];
        Routes.CollectionChanged += RoutesChanged;
        Arrival.PropertyChanged += (_, _) => MarkDirty();
        Service.PropertyChanged += (_, _) => MarkDirty();
        Failures.PropertyChanged += (_, _) => MarkDirty();
        Repair.PropertyChanged += (_, _) => MarkDirty();
        SetupTime.PropertyChanged += (_, _) => MarkDirty();
        MinimumStay.PropertyChanged += (_, _) => MarkDirty();
        AddTypeTimeCommand = new RelayCommand(AddTypeTime);
        MoveRouteUp = new RelayCommand(() => MoveRoute(-1), () => SelectedRoute is { } r && Routes.IndexOf(r) > 0);
        MoveRouteDown = new RelayCommand(() => MoveRoute(1), () => SelectedRoute is { } r && Routes.Contains(r) && Routes.IndexOf(r) < Routes.Count - 1);
        SwapOutputsCommand = new RelayCommand(() => Routes.Move(0, 1), () => Routes.Count == 2);
        AddStageCommand = new RelayCommand(AddStage);
        PreviewCommand = new RelayCommand(Preview);
        AddIngredientCommand = new RelayCommand(() => AddIngredient("", "1"));
        AddAttributeCommand = new RelayCommand(AddAttribute);
    }

    /// <summary>Time between arrivals of a source.</summary>
    public DistributionEditorViewModel Arrival { get; } = new();
    /// <summary>Processing time of a machine.</summary>
    public DistributionEditorViewModel Service { get; } = new(allowExpression: true);
    /// <summary>Clock time between failures of a machine, counted from the end of each repair.</summary>
    public DistributionEditorViewModel Failures { get; } = new();
    /// <summary>Repair duration of a machine.</summary>
    public DistributionEditorViewModel Repair { get; } = new();
    public bool HasBreakdowns { get => _hasBreakdowns; set => Edit(ref _hasBreakdowns, value); }
    /// <summary>Preparation time of a machine before processing.</summary>
    public DistributionEditorViewModel SetupTime { get; } = new();
    public bool HasSetup { get => _hasSetup; set => Edit(ref _hasSetup, value); }
    /// <summary>Entities the machine works on at once, each with its own time.</summary>
    public string MachineCapacity { get => _machineCapacity; set => Edit(ref _machineCapacity, value); }
    public bool HasShifts { get => _hasShifts; set { Edit(ref _hasShifts, value); Raise(nameof(ShiftSummary)); } }
    /// <summary>Length of the cycle in hours.</summary>
    public string ShiftCycle { get => _shiftCycle; set { Edit(ref _shiftCycle, value); Raise(nameof(ShiftSummary)); } }
    /// <summary>Work periods as clock times, «6:00-14:00; 14:30-22:00».</summary>
    public string ShiftPeriods { get => _shiftPeriods; set { Edit(ref _shiftPeriods, value); Raise(nameof(ShiftSummary)); } }
    public IReadOnlyList<Choice<ShiftEnd>> ShiftEndOptions { get; } = Array.AsReadOnly(new[]
    {
        new Choice<ShiftEnd>(ShiftEnd.Finish, "Termina la pieza en curso"),
        new Choice<ShiftEnd>(ShiftEnd.Pause, "Se detiene y sigue en el próximo turno")
    });
    public Choice<ShiftEnd> ShiftEndChoice { get => _shiftEndChoice; set => Edit(ref _shiftEndChoice, value); }
    /// <summary>Hours of work per cycle as typed, or empty while a field is invalid.</summary>
    public string ShiftSummary
    {
        get
        {
            try
            {
                var shifts = BuildShifts();
                return $"Trabaja {Hours(shifts.WorkPerCycle)} h de cada {Hours(shifts.Cycle)} ({(shifts.WorkPerCycle / shifts.Cycle).ToString("P0", CultureInfo.CurrentCulture)})";
            }
            catch (ArgumentException) { return ""; }
        }
    }
    public IReadOnlyList<Choice<SetupMode>> SetupModeOptions { get; } = Array.AsReadOnly(new[]
    {
        new Choice<SetupMode>(SetupMode.OnTypeChange, "Al cambiar de tipo de entidad"),
        new Choice<SetupMode>(SetupMode.Always, "Antes de cada entidad")
    });
    public Choice<SetupMode> SetupModeChoice { get => _setupModeChoice; set => Edit(ref _setupModeChoice, value); }
    // Batching, assembling and splitting exclude each other: checking one clears the others.
    public bool HasBatch
    {
        get => _hasBatch;
        set { if (value) { HasAssembly = false; HasSplit = false; } Edit(ref _hasBatch, value); }
    }
    public bool HasAssembly
    {
        get => _hasAssembly;
        set { if (value) { HasBatch = false; HasSplit = false; } Edit(ref _hasAssembly, value); }
    }
    /// <summary>Parts as type:count separated by semicolons; a bare type means one part.</summary>
    public string AssemblyRecipe
    {
        get => _assemblyRecipe;
        set
        {
            Edit(ref _assemblyRecipe, value);
            if (!_syncRecipe) ReadIngredients(value);
        }
    }
    public string AssemblyOutput { get => _assemblyOutput; set => Edit(ref _assemblyOutput, value); }
    public bool HasSplit
    {
        get => _hasSplit;
        set
        {
            if (value) { HasBatch = false; HasAssembly = false; }
            else if (!_loading) SeparateOutputs = false;
            Edit(ref _hasSplit, value);
            if (!_loading) Raise(nameof(RoutingOptions));
        }
    }
    public ICommand MoveRouteUp { get; }
    public ICommand MoveRouteDown { get; }
    private void MoveRoute(int offset)
    {
        var route = SelectedRoute!;
        var index = Routes.IndexOf(route);
        Routes.Move(index, index + offset);
        SelectedRoute = route;
    }

    public ICommand SwapOutputsCommand { get; }
    public bool SeparateOutputs
    {
        get => RoutingChoice.Value == RoutingRule.ByOutput;
        set
        {
            if (value == SeparateOutputs) return;
            var rule = value ? RoutingRule.ByOutput : Routes.Count > 1 ? RoutingRule.RoundRobin : RoutingRule.Fixed;
            RoutingChoice = RoutingOptions.Single(o => o.Value == rule);
        }
    }
    public string OutputSummary
    {
        get
        {
            var first = Routes.ElementAtOrDefault(0)?.TargetId ?? "sin conectar";
            var second = Routes.ElementAtOrDefault(1)?.TargetId ?? "sin conectar";
            return UnpackContainer ? $"Piezas → {first}\nCaja → {second}" : $"Copias → {first}\nOriginal → {second}";
        }
    }
    public string SplitCount { get => _splitCount; set => Edit(ref _splitCount, value); }
    /// <summary>Type of the pieces that leave; empty keeps the original type (original plus copies).</summary>
    public string SplitOutput { get => _splitOutput; set => Edit(ref _splitOutput, value); }
    public string BatchSize { get => _batchSize; set => Edit(ref _batchSize, value); }
    /// <summary>Seconds after the first entity before an incomplete batch starts; empty waits for a full batch.</summary>
    public string BatchMaxWait { get => _batchMaxWait; set => Edit(ref _batchMaxWait, value); }

    public IReadOnlyList<Choice<RoutingRule>> RoutingOptions => HasSplit ? SplitRules : CommonRules;
    private static readonly IReadOnlyList<Choice<RoutingRule>> SplitRules = Array.AsReadOnly(new[]
    {
        new Choice<RoutingRule>(RoutingRule.Fixed, "Destino fijo"),
        new Choice<RoutingRule>(RoutingRule.RoundRobin, "Por turnos"),
        new Choice<RoutingRule>(RoutingRule.ShortestQueue, "Cola más corta"),
        new Choice<RoutingRule>(RoutingRule.Weighted, "Por pesos"),
        new Choice<RoutingRule>(RoutingRule.ByType, "Según tipo"),
        new Choice<RoutingRule>(RoutingRule.ByAttribute, "Según atributo"),
        new Choice<RoutingRule>(RoutingRule.FirstAvailable, "Primer destino libre"),
        new Choice<RoutingRule>(RoutingRule.RandomAvailable, "Al azar entre los libres"),
        new Choice<RoutingRule>(RoutingRule.ByExpression, "Según expresión"),
        new Choice<RoutingRule>(RoutingRule.ByOutput, "Separar piezas y original")
    });
    private static readonly IReadOnlyList<Choice<RoutingRule>> CommonRules =
        Array.AsReadOnly(SplitRules.Where(option => option.Value != RoutingRule.ByOutput).ToArray());
    public IReadOnlyList<Choice<QueueDiscipline>> DisciplineOptions { get; } = Array.AsReadOnly(new[]
    {
        new Choice<QueueDiscipline>(QueueDiscipline.Fifo, "FIFO · orden de llegada"),
        new Choice<QueueDiscipline>(QueueDiscipline.Priority, "Prioridad"),
        new Choice<QueueDiscipline>(QueueDiscipline.Lifo, "LIFO · última entrada primero"),
        new Choice<QueueDiscipline>(QueueDiscipline.Random, "Aleatoria · sorteo al entrar"),
        new Choice<QueueDiscipline>(QueueDiscipline.Attribute, "Atributo · menor valor primero")
    });
    public bool HasNode => _node is not null;
    public bool HasRouting => _node is not null and not SinkNodeDefinition and not OperatorPoolNodeDefinition and not TransporterPoolNodeDefinition
        and not WaypointNodeDefinition and not ResourceNodeDefinition;
    /// <summary>A waypoint: its routes are the aisle stretches drawn from it.</summary>
    public bool IsWaypoint => _node is WaypointNodeDefinition;
    public bool IsTransporters => _node is TransporterPoolNodeDefinition;
    /// <summary>Transporter group: free vehicles without requests go back to the group.</summary>
    public bool FleetReturnHome { get => _fleetReturnHome; set => Edit(ref _fleetReturnHome, value); }
    public string FleetCount { get => _fleetCount; set => Edit(ref _fleetCount, value); }
    public string FleetSpeed { get => _fleetSpeed; set { Edit(ref _fleetSpeed, value); Raise(nameof(FleetSummary)); } }
    public string FleetLoad { get => _fleetLoad; set { Edit(ref _fleetLoad, value); Raise(nameof(FleetSummary)); } }
    public string FleetUnload { get => _fleetUnload; set { Edit(ref _fleetUnload, value); Raise(nameof(FleetSummary)); } }
    /// <summary>Pieces a vehicle can carry on one trip.</summary>
    public string FleetCapacity { get => _fleetCapacity; set => Edit(ref _fleetCapacity, value); }
    public bool IsStorage => _node is StorageNodeDefinition;
    public string StorageBays { get => _storageBays; set { Edit(ref _storageBays, value); Raise(nameof(StorageSummary)); } }
    public string StorageLevels { get => _storageLevels; set { Edit(ref _storageLevels, value); Raise(nameof(StorageSummary)); } }
    /// <summary>Storage: a piece stays at least this long before it can leave.</summary>
    public bool HasMinimumStay { get => _hasMinimumStay; set => Edit(ref _hasMinimumStay, value); }
    public DistributionEditorViewModel MinimumStay { get; } = new();
    /// <summary>Places and size of the rack as typed, or empty while a field is invalid.</summary>
    public string StorageSummary
    {
        get
        {
            try
            {
                var rack = BuildStorage(stay: false);
                return $"Caben {rack.Capacity:N0} piezas · ocupa {rack.Bays:N0} × 1,2 m";
            }
            catch (ArgumentException) { return ""; }
        }
    }
    /// <summary>A worked example of a trip with the values as typed, or empty while a field is invalid.</summary>
    public string FleetSummary
    {
        get
        {
            try
            {
                var fleet = BuildFleet();
                var trip = 10 / fleet.Speed + fleet.LoadTime + fleet.UnloadTime;
                return $"10 m cargado: {trip.ToString("0.##", CultureInfo.CurrentCulture)} s con carga y descarga";
            }
            catch (ArgumentException) { return ""; }
        }
    }
    /// <summary>Transporter groups of the plant, for the sending element to choose from.</summary>
    public IReadOnlyList<string> TransporterGroups { get; private set; } = [];
    public bool UsesTransporter
    {
        get => _usesTransporter;
        set
        {
            if (value && Transporter is null && TransporterGroups.Count > 0) Transporter = TransporterGroups[0];
            Edit(ref _usesTransporter, value);
        }
    }
    public string? Transporter { get => _transporter; set => Edit(ref _transporter, value); }

    /// <summary>Sets the plant's transporter groups before <see cref="Load"/>.</summary>
    public void SetTransporterGroups(IEnumerable<string> groups)
    {
        TransporterGroups = groups.Order(StringComparer.CurrentCulture).ToArray();
        Raise(nameof(TransporterGroups));
    }
    public bool IsConveyor => _node is ConveyorNodeDefinition;
    public string BeltLength { get => _beltLength; set { Edit(ref _beltLength, value); Raise(nameof(BeltSummary)); } }
    public string BeltSpeed { get => _beltSpeed; set { Edit(ref _beltSpeed, value); Raise(nameof(BeltSummary)); } }
    public string BeltSpacing { get => _beltSpacing; set { Edit(ref _beltSpacing, value); Raise(nameof(BeltSummary)); } }
    /// <summary>Travel time and capacity of the belt as typed, or empty while a field is invalid.</summary>
    public string BeltSummary
    {
        get
        {
            try
            {
                var belt = BuildBelt();
                var duration = belt.TravelTime + belt.Checkpoints.Sum(point => point.Dwell);
                var unit = _node?.Profile switch { FlowProfile.Walkway => "personas", FlowProfile.Pipe => "L", _ => "piezas" };
                return $"Recorrido {duration.ToString("0.##", CultureInfo.CurrentCulture)} s · caben {belt.Capacity:N0} {unit}";
            }
            catch (ArgumentException) { return ""; }
        }
    }
    public bool IsOperators => _node is OperatorPoolNodeDefinition;
    /// <summary>Operator group: how many operators it has.</summary>
    public string OperatorCount { get => _operatorCount; set => Edit(ref _operatorCount, value); }
    /// <summary>Operator group: they walk to the machines at <see cref="WalkSpeed"/> m/s instead of being there at once.</summary>
    public bool OperatorsWalk { get => _operatorsWalk; set => Edit(ref _operatorsWalk, value); }
    public IReadOnlyList<Choice<OperatorDispatchMode>> OperatorDispatchOptions { get; } =
    [
        new(OperatorDispatchMode.Fifo, "Orden de solicitud"),
        new(OperatorDispatchMode.Priority, "Prioridad"),
        new(OperatorDispatchMode.PreemptivePriority, "Interrumpir recogidas"),
        new(OperatorDispatchMode.PreemptiveTasks, "Interrumpir viajes a máquinas y recogidas")
    ];

    public OperatorDispatchMode OperatorDispatch { get => _operatorDispatch; set => Edit(ref _operatorDispatch, value); }
    public string WalkSpeed { get => _walkSpeed; set => Edit(ref _walkSpeed, value); }
    /// <summary>Walking operators that are free walk back to the group.</summary>
    public bool OperatorsReturnHome { get => _operatorsReturnHome; set => Edit(ref _operatorsReturnHome, value); }
    /// <summary>Operator groups of the plant, for the machine to choose from.</summary>
    public IReadOnlyList<string> OperatorGroups { get; private set; } = [];
    public bool HasOperators
    {
        get => _hasOperators;
        set
        {
            if (value && OperatorGroup is null && OperatorGroups.Count > 0) OperatorGroup = OperatorGroups[0];
            Edit(ref _hasOperators, value);
        }
    }
    public string? OperatorGroup { get => _operatorGroup; set => Edit(ref _operatorGroup, value); }
    private string _operatorPriority = "0";
    public string OperatorPriority { get => _operatorPriority; set => Edit(ref _operatorPriority, value); }
    public string OperatorsNeeded { get => _operatorsNeeded; set => Edit(ref _operatorsNeeded, value); }
    public IReadOnlyList<Choice<OperatorMode>> OperatorModeOptions { get; } = Array.AsReadOnly(new[]
    {
        new Choice<OperatorMode>(OperatorMode.Processing, "Para procesar"),
        new Choice<OperatorMode>(OperatorMode.Setup, "Para preparar"),
        new Choice<OperatorMode>(OperatorMode.SetupAndProcessing, "Para preparar y procesar")
    });
    public Choice<OperatorMode> OperatorModeChoice { get => _operatorModeChoice; set => Edit(ref _operatorModeChoice, value); }

    /// <summary>Sets the plant's operator groups (id → size) before <see cref="Load"/>.</summary>
    public void SetOperatorGroups(IReadOnlyDictionary<string, int> groups)
    {
        _groupSizes = groups;
        OperatorGroups = groups.Keys.Order(StringComparer.CurrentCulture).ToArray();
        Raise(nameof(OperatorGroups));
    }
    public bool IsSource => _node is SourceNodeDefinition;
    public bool IsQueue => _node is QueueNodeDefinition;
    public bool IsProcessor => _node is ProcessorNodeDefinition;
    public bool IsDirty { get => _isDirty; private set => Set(ref _isDirty, value); }
    public string Title => _node?.Id ?? "Sin selección";
    public string Role => _node is null ? "Selecciona un elemento" : MachineCatalog.Name(_node);
    private bool _independent, _reverse;
    private string _quantity = "1", _unpackLimit = "";
    public string Quantity { get => _quantity; set => Edit(ref _quantity, value); }
    public bool Independent { get => _independent; set => Edit(ref _independent, value); }
    public string UnpackLimit { get => _unpackLimit; set => Edit(ref _unpackLimit, value); }
    public bool Reverse { get => _reverse; set => Edit(ref _reverse, value); }
    public bool IsHandling => _node is ProcessorNodeDefinition { IsHandlingStation: true };
    private bool _valveClosed;
    public bool ValveClosed { get => _valveClosed; set => Edit(ref _valveClosed, value); }
    public bool IsValve => _node?.Profile == FlowProfile.Valve;
    public bool CanBeUnlimited => _node?.Profile != FlowProfile.Tank;
    public string CapacityCaption => CanBeUnlimited ? "Capacidad" : "Capacidad (L)";
    public bool ShowFlowHelp => _node?.Profile != null && !IsValve;
    public string FlowHelp => _node?.Profile != null ? MachineCatalog.Describe(MachineCatalog.Of(_node)).Help : "";
    public bool CanChangeCycleShape => !IsHandling && !IsValve;
    public string ServiceLabel => IsValve ? "Tiempo por litro" : MachineCatalog.FirstPhase((_node as ProcessorNodeDefinition)?.Role);
    public string MachineHelp => _node is ProcessorNodeDefinition p ? MachineCatalog.Describe(MachineCatalog.Of(p)).Help : "";
    public bool ShowAssembly => HasBatch || HasAssembly || HasSplit;
    public bool ShowStages => Stages.Count > 0;
    private string _releaseSize = "1", _releaseWait = "", _sortAttribute = "";
    private bool _stackItems;
    public string ReleaseSize { get => _releaseSize; set => Edit(ref _releaseSize, value); }
    public string ReleaseWait { get => _releaseWait; set => Edit(ref _releaseWait, value); }
    public string SortAttribute { get => _sortAttribute; set => Edit(ref _sortAttribute, value); }
    public bool StackItems { get => _stackItems; set => Edit(ref _stackItems, value); }
    public string FirstArrival { get => _firstArrival; set => Edit(ref _firstArrival, value); }
    public IReadOnlyList<Choice<ArrivalMode>> ArrivalModeOptions { get; } = Array.AsReadOnly(new[]
    {
        new Choice<ArrivalMode>(ArrivalMode.Interval, "Cada cierto tiempo"),
        new Choice<ArrivalMode>(ArrivalMode.Table, "Según una tabla"),
        new Choice<ArrivalMode>(ArrivalMode.Shared, "Tabla global")
    });
    public Choice<ArrivalMode> ArrivalModeChoice
    {
        get => _arrivalModeChoice;
        set { Edit(ref _arrivalModeChoice, value); Raise(nameof(IsIntervalArrival)); Raise(nameof(IsTableArrival)); Raise(nameof(IsSharedArrival)); }
    }
    public bool IsIntervalArrival => _arrivalModeChoice.Value == ArrivalMode.Interval;
    private string _sharedTableName = "";
    public string SharedTableName { get => _sharedTableName; set => Edit(ref _sharedTableName, value ?? ""); }
    public bool IsSharedArrival => _arrivalModeChoice.Value == ArrivalMode.Shared;
    public bool IsTableArrival => _arrivalModeChoice.Value == ArrivalMode.Table;
    /// <summary>Arrivals by interval only inside the periods of <see cref="ArrivalPeriods"/>.</summary>
    public bool HasArrivalSchedule { get => _hasArrivalSchedule; set { Edit(ref _hasArrivalSchedule, value); Raise(nameof(ArrivalScheduleSummary)); } }
    /// <summary>Length of the arrival schedule's cycle in hours.</summary>
    public string ArrivalCycle { get => _arrivalCycle; set { Edit(ref _arrivalCycle, value); Raise(nameof(ArrivalScheduleSummary)); } }
    /// <summary>Periods in which parts arrive, «8:00-12:00; 13:00-17:00».</summary>
    public string ArrivalPeriods { get => _arrivalPeriods; set { Edit(ref _arrivalPeriods, value); Raise(nameof(ArrivalScheduleSummary)); } }
    /// <summary>Hours open per cycle as typed, or empty while a field is invalid.</summary>
    public string ArrivalScheduleSummary
    {
        get
        {
            try
            {
                var schedule = BuildArrivalSchedule();
                return $"Llegan durante {Hours(schedule.WorkPerCycle)} h de cada {Hours(schedule.Cycle)} ({(schedule.WorkPerCycle / schedule.Cycle).ToString("P0", CultureInfo.CurrentCulture)})";
            }
            catch (ArgumentException) { return ""; }
        }
    }
    /// <summary>The arrival table as text, one «hora cantidad [tipo N]» per line.</summary>
    public string ArrivalRows { get => _arrivalRows; set { Edit(ref _arrivalRows, value); Raise(nameof(ArrivalTableSummary)); } }
    public bool RepeatsTable { get => _repeatsTable; set { Edit(ref _repeatsTable, value); Raise(nameof(ArrivalTableSummary)); } }
    /// <summary>Hours after which the table repeats.</summary>
    public string TableCycle { get => _tableCycle; set { Edit(ref _tableCycle, value); Raise(nameof(ArrivalTableSummary)); } }
    /// <summary>Parts and arrivals per pass of the table as typed, or empty while a field is invalid.</summary>
    public string ArrivalTableSummary
    {
        get
        {
            try
            {
                var table = BuildArrivalTable();
                var parts = $"{table.PerCycle:N0} {(table.PerCycle == 1 ? "pieza" : "piezas")} en {table.Rows.Count:N0} {(table.Rows.Count == 1 ? "llegada" : "llegadas")}";
                return table.Cycle is { } cycle ? $"{parts}, cada {Hours(cycle)} h" : $"{parts}, una vez";
            }
            catch (ArgumentException) { return ""; }
        }
    }
    /// <summary>First parameter of the arrival distribution (the value, for a constant).</summary>
    public string Interval { get => Arrival.First; set => Arrival.First = value; }
    public string Count { get => _count; set => Edit(ref _count, value); }
    public string Priority { get => _priority; set => Edit(ref _priority, value); }
    /// <summary>Source entity types as "type:weight" pairs separated by semicolons; empty means type 1.</summary>
    public string EntityTypes { get => _entityTypes; set => Edit(ref _entityTypes, value); }
    /// <summary>Machine times for specific entity types; other types use <see cref="Service"/>.</summary>
    public ObservableCollection<TypeTimeViewModel> TypeTimes { get; } = [];
    public string NewTimeType { get => _newTimeType; set => Set(ref _newTimeType, value); }
    public string TypeTimeError { get => _typeTimeError; private set => Set(ref _typeTimeError, value); }
    public ICommand AddTypeTimeCommand { get; }
    /// <summary>Attributes the source gives its parts, in the order they are drawn.</summary>
    public ObservableCollection<AttributeViewModel> Attributes { get; } = [];
    public string NewAttributeName { get => _newAttributeName; set => Set(ref _newAttributeName, value); }
    public string AttributeError { get => _attributeError; private set => Set(ref _attributeError, value); }
    public ICommand AddAttributeCommand { get; }
    /// <summary>Machine: its time is multiplied by an attribute of the part.</summary>
    public bool HasTimeAttribute { get => _hasTimeAttribute; set => Edit(ref _hasTimeAttribute, value); }
    public string TimeAttribute { get => _timeAttribute; set => Edit(ref _timeAttribute, value); }
    /// <summary>Attribute names the plant's sources give, to choose from.</summary>
    public IReadOnlyList<string> KnownAttributes { get; private set; } = [];
    public void SetKnownAttributes(IEnumerable<string> names)
    {
        KnownAttributes = names.ToArray();
        Raise(nameof(KnownAttributes));
    }
    /// <summary>First parameter of the processing distribution (the value, for a constant).</summary>
    public string ProcessingTime { get => Service.First; set => Service.First = value; }
    public string Capacity { get => _capacity; set => Edit(ref _capacity, value); }
    public bool Unlimited { get => _unlimited; set => Edit(ref _unlimited, value); }
    public Choice<RoutingRule> RoutingChoice
    {
        get => _routingChoice;
        set { if (value is null) return; Edit(ref _routingChoice, value); Raise(nameof(IsByAttribute)); Raise(nameof(IsByExpression)); Raise(nameof(SeparateOutputs)); Raise(nameof(RouteHelp)); }
    }
    /// <summary>Routes are chosen by the first condition that holds.</summary>
    public string RouteHelp => RoutingChoice.Value switch
    {
        RoutingRule.Fixed => "Conecta un único destino. Si está ocupado, la pieza espera.",
        RoutingRule.RoundRobin => "Alterna entre las salidas disponibles siguiendo el orden de la tabla.",
        RoutingRule.ShortestQueue => "Usa solo colas. En caso de empate gana la primera disponible.",
        RoutingRule.Weighted => "Sortea según pesos relativos. Si el destino está lleno, espera por él.",
        RoutingRule.ByType => "Indica un tipo por salida. Deja una fila sin tipo para los demás.",
        RoutingRule.ByAttribute => "Se usa la primera condición válida. Deja una fila sin condición como alternativa.",
        RoutingRule.FirstAvailable => "Prueba las salidas en orden hasta encontrar una disponible.",
        RoutingRule.RandomAvailable => "Sortea entre destinos libres con peso positivo.",
        RoutingRule.ByExpression => "La expresión debe dar un número entero de salida, desde 1.",
        RoutingRule.ByOutput => "S1 recibe copias o piezas. S2 recibe el original o la caja.",
        _ => ""
    };

    public bool IsByAttribute => RoutingChoice.Value == RoutingRule.ByAttribute;
    public Choice<QueueDiscipline> DisciplineChoice { get => _disciplineChoice; set => Edit(ref _disciplineChoice, value); }
    public ObservableCollection<RouteViewModel> Routes { get; } = [];
    public RouteViewModel? SelectedRoute { get => _selectedRoute; set => Set(ref _selectedRoute, value); }

    public void Load(FlowNodeDefinition? node)
    {
        _loading = true;
        try
        {
            _node = node;
            ValveClosed = node?.ValveClosed ?? false;
            UnitIndex = node?.TimeUnit is { } unit ? (int)unit + 1 : 0;
            PreviewText = "";
            var processing = (node as ProcessorNodeDefinition)?.Processor;
            var minimumStay = (node as StorageNodeDefinition)?.Storage.MinimumStay;
            FirstArrival = "0"; Count = "1"; Priority = "0"; Capacity = "1"; Unlimited = true; EntityTypes = "";
            ArrivalModeChoice = ArrivalModeOptions[0];
            SharedTableName = "";
            HasArrivalSchedule = false; ArrivalCycle = "24"; ArrivalPeriods = DefaultArrivalPeriods;
            ArrivalRows = DefaultArrivalRows; RepeatsTable = true; TableCycle = "24";
            TypeTimes.Clear(); NewTimeType = "2"; TypeTimeError = "";
            Attributes.Clear(); NewAttributeName = "peso"; AttributeError = "";
            HasTimeAttribute = false; TimeAttribute = KnownAttributes.FirstOrDefault() ?? "";
            HasBreakdowns = false;
            Failures.Load(processing?.Breakdowns?.TimeBetweenFailures ?? new ExponentialDistribution(600));
            Repair.Load(processing?.Breakdowns?.RepairTime ?? new ExponentialDistribution(60));
            HasSetup = false;
            MachineCapacity = "1";
            HasShifts = false; ShiftCycle = "24"; ShiftPeriods = DefaultShiftPeriods; ShiftEndChoice = ShiftEndOptions[0];
            SetupModeChoice = SetupModeOptions[0];
            SetupTime.Load(processing?.Setup?.Time ?? new ConstantDistribution(1));
            HasBatch = false; BatchSize = "4"; BatchMaxWait = "";
            Ingredients.Clear(); KeepParts = false;
            HasAssembly = false; AssemblyRecipe = "1:1; 2:4"; AssemblyOutput = "3";
            HasSplit = false; SplitCount = "2"; SplitOutput = "";
            UnpackLimit = ""; Reverse = false;
            PackIntoContainer = false; UnpackContainer = false;
            Stages.Clear();
            OperatorPriority = "0"; OperatorCount = "1"; OperatorGroup = null; HasOperators = false; OperatorsNeeded = "1"; OperatorModeChoice = OperatorModeOptions[0];
            OperatorsWalk = false; WalkSpeed = "1"; OperatorsReturnHome = false;
            OperatorDispatch = OperatorDispatchMode.Fifo;
            if (node is OperatorPoolNodeDefinition pool)
            {
                OperatorCount = pool.Pool.Count.ToString(CultureInfo.InvariantCulture);
                OperatorsWalk = pool.Pool.WalkSpeed is not null;
                WalkSpeed = Format(pool.Pool.WalkSpeed ?? 1);
                OperatorsReturnHome = pool.Pool.ReturnHome;
                OperatorDispatch = pool.Pool.Dispatch;
            }
            BeltLength = "10"; BeltSpeed = "1"; BeltSpacing = "1";
            SetBeltCheckpoints([]);
            FleetCount = "1"; FleetSpeed = "1"; FleetLoad = "0"; FleetUnload = "0"; FleetReturnHome = false; FleetCapacity = "1";
            LoadAgvBattery((node as TransporterPoolNodeDefinition)?.Fleet.Battery);
            if (node is TransporterPoolNodeDefinition fleet)
            {
                FleetReturnHome = fleet.Fleet.ReturnHome;
                FleetCapacity = fleet.Fleet.Capacity.ToString(CultureInfo.InvariantCulture);
                FleetCount = fleet.Fleet.Count.ToString(CultureInfo.InvariantCulture);
                FleetSpeed = Format(fleet.Fleet.Speed);
                FleetLoad = Format(fleet.Fleet.LoadTime);
                FleetUnload = Format(fleet.Fleet.UnloadTime);
            }
            Transporter = node?.Routing.TransporterId;
            UsesTransporter = node?.Routing.TransporterId is not null;
            if (node is ConveyorNodeDefinition conveyor)
            {
                BeltLength = Format(conveyor.Conveyor.Length);
                BeltSpeed = Format(conveyor.Conveyor.Speed);
                BeltSpacing = Format(conveyor.Conveyor.Spacing);
                SetBeltCheckpoints(conveyor.Conveyor.Checkpoints.IsDefault ? [] : conveyor.Conveyor.Checkpoints);
            }
            StorageBays = "4"; StorageLevels = "3"; HasMinimumStay = minimumStay is not null;
            LoadStoragePicking((node as StorageNodeDefinition)?.Storage.Picking);
            MinimumStay.Load(minimumStay ?? new ConstantDistribution(60));
            if (node is StorageNodeDefinition storage)
            {
                StorageBays = storage.Storage.Bays.ToString(CultureInfo.InvariantCulture);
                StorageLevels = storage.Storage.Levels.ToString(CultureInfo.InvariantCulture);
            }
            Arrival.Load((node as SourceNodeDefinition)?.Source.ArrivalInterval ?? new ConstantDistribution(1));
            Service.Load(processing?.ProcessingTime ?? new ConstantDistribution(1));
            RoutingChoice = SplitRules.Single(x => x.Value == (node?.Routing.Rule ?? RoutingRule.Fixed));
            LoadPull(node);
            LoadCosts(node);
            DisciplineChoice = DisciplineOptions[0];
            if (node is SourceNodeDefinition source)
            {
                Quantity = source.Source.Quantity.ToString();
                Independent = source.Source.IndependentArrivals;
                FirstArrival = Format(source.Source.FirstArrivalTime);
                Count = source.Source.Count == long.MaxValue ? "" : source.Source.Count.ToString(CultureInfo.InvariantCulture);
                Priority = source.Source.Priority.ToString(CultureInfo.InvariantCulture);
                EntityTypes = source.Source.Types is { } types
                    ? string.Join("; ", types.Select(share => $"{share.Type}:{Format(share.Weight)}"))
                    : "";
                if (source.Source.Schedule is { } schedule)
                {
                    HasArrivalSchedule = true;
                    ArrivalCycle = Format(schedule.Cycle / 3600);
                    ArrivalPeriods = ShiftText.Format(schedule.Periods);
                }
                if (source.Source.TableName is { } shared)
                {
                    ArrivalModeChoice = ArrivalModeOptions.Single(option => option.Value == ArrivalMode.Shared);
                    SharedTableName = shared;
                }
                if (source.Source.Table is { } table)
                {
                    ArrivalModeChoice = ArrivalModeOptions.Single(option => option.Value == ArrivalMode.Table);
                    ArrivalRows = ArrivalTableText.Format(table.Rows);
                    RepeatsTable = table.Cycle is not null;
                    TableCycle = table.Cycle is { } cycle ? Format(cycle / 3600) : "24";
                }
                foreach (var attribute in source.Source.Attributes ?? []) CreateAttribute(attribute.Name, attribute.Type).Editor.Load(attribute.Value);
            }
            if (node is QueueNodeDefinition queue)
            {
                Unlimited = queue.Queue.Capacity is null;
                Capacity = (queue.Queue.Capacity ?? 1).ToString(CultureInfo.InvariantCulture);
                ReleaseSize = queue.Queue.ReleaseSize.ToString(CultureInfo.InvariantCulture);
                ReleaseWait = queue.Queue.ReleaseWait?.ToString(CultureInfo.CurrentCulture) ?? "";
                SortAttribute = queue.Queue.SortAttribute ?? "";
                StackItems = queue.Queue.StackItems;
                DisciplineChoice = DisciplineOptions.Single(x => x.Value == queue.Queue.Discipline);
            }
            if (node is ProcessorNodeDefinition processor)
            {
                MachineCapacity = processor.Processor.Capacity.ToString(CultureInfo.InvariantCulture);
                if (processor.Processor.Shifts is { } shifts)
                {
                    HasShifts = true;
                    ShiftCycle = Format(shifts.Cycle / 3600);
                    ShiftPeriods = ShiftText.Format(shifts.Periods);
                    ShiftEndChoice = ShiftEndOptions.Single(option => option.Value == shifts.AtEnd);
                }
                foreach (var time in processor.Processor.TimesByType ?? []) CreateTypeTime(time.Type).Editor.Load(time.Time);
                if (processor.Processor.TimeAttribute is { } timed)
                {
                    HasTimeAttribute = true;
                    TimeAttribute = timed;
                }
                HasBreakdowns = processing?.Breakdowns is not null;
                if (processor.Processor.Setup is { } setup)
                {
                    HasSetup = true;
                    SetupModeChoice = SetupModeOptions.Single(option => option.Value == setup.Mode);
                }
                if (processor.Processor.Batch is { } batch)
                {
                    HasBatch = true;
                    BatchSize = batch.Size.ToString(CultureInfo.InvariantCulture);
                    BatchMaxWait = batch.MaxWait is { } wait ? Format(wait) : "";
                }
                foreach (var stage in processor.Processor.Stages) AddStage(stage);
                if (processor.Processor.Assembly is { } assembly)
                {
                    HasAssembly = true;
                    PackIntoContainer = assembly.PackIntoContainer;
                    AssemblyRecipe = string.Join("; ", assembly.Parts.Select(part => $"{part.Type}:{part.Count}"));
                    KeepParts = assembly.KeepParts;
                    for (var index = 0; index < assembly.Parts.Count; index++)
                        Ingredients[index].Origin = assembly.Parts[index].Origin ?? "";
                    AssemblyOutput = assembly.OutputType.ToString(CultureInfo.InvariantCulture);
                }
                if (processor.Processor.Operators is { } use)
                {
                    OperatorGroup = use.PoolId;
                    HasOperators = true;
                    OperatorPriority = use.Priority.ToString(CultureInfo.InvariantCulture);
                    OperatorsNeeded = use.Count.ToString(CultureInfo.InvariantCulture);
                    OperatorModeChoice = OperatorModeOptions.Single(option => option.Value == use.Mode);
                }
                if (processor.Processor.Split is { } split)
                {
                    HasSplit = true;
                    UnpackContainer = split.UnpackContainer;
                    UnpackLimit = split.UnpackLimit?.ToString() ?? "";
                    Reverse = split.ReverseOrder;
                    SplitCount = split.Count.ToString(CultureInfo.InvariantCulture);
                    SplitOutput = split.OutputType?.ToString(CultureInfo.InvariantCulture) ?? "";
                }
            }
            SelectedRoute = null;
            Routes.Clear();
            if (node is not null)
                foreach (var route in node.Routing.Routes)
                    Routes.Add(new RouteViewModel(route.TargetId, route.Weight, route.Type, route.Condition, route.ConditionExpression?.Text)
                    { OneWay = route.OneWay, Exclusive = route.Exclusive });
            LoadLogic(node);
            CustomLogic.Load(node);
            foreach (var name in new[] { nameof(RoutingOptions), nameof(RoutingChoice), nameof(HasNode), nameof(HasRouting), nameof(IsSource), nameof(IsQueue), nameof(IsProcessor), nameof(IsOperators), nameof(IsConveyor), nameof(BeltSummary), nameof(IsTransporters), nameof(FleetSummary), nameof(IsWaypoint), nameof(IsStorage), nameof(StorageSummary), nameof(ShiftSummary), nameof(ArrivalScheduleSummary), nameof(ArrivalTableSummary), nameof(IsIntervalArrival), nameof(IsTableArrival), nameof(IsByAttribute), nameof(Title), nameof(Role), nameof(ShowAssembly), nameof(ShowStages), nameof(IsHandling), nameof(CanChangeCycleShape), nameof(ServiceLabel), nameof(MachineHelp), nameof(IsValve), nameof(ValveClosed), nameof(CanBeUnlimited), nameof(CapacityCaption), nameof(ShowFlowHelp), nameof(FlowHelp) }) Raise(name);
        }
        finally { _loading = false; IsDirty = false; }
    }

    private int _unitIndex;
    private DurationUnit _projectUnit;
    public int UnitIndex
    {
        get => _unitIndex;
        set
        {
            if (value is < 0 or > 4 || value == _unitIndex) return;
            Edit(ref _unitIndex, value);
            Raise(nameof(EffectiveUnit));
        }
    }
    public DurationUnit EffectiveUnit => UnitIndex == 0 ? _projectUnit : (DurationUnit)(UnitIndex - 1);
    public string InheritedUnit => _projectUnit switch
    {
        DurationUnit.Seconds => "Predeterminado (segundos)",
        DurationUnit.Minutes => "Predeterminado (minutos)",
        DurationUnit.Hours => "Predeterminado (horas)",
        DurationUnit.Days => "Predeterminado (días)",
        _ => throw new ArgumentOutOfRangeException(nameof(_projectUnit))
    };
    internal void UseProjectUnit(DurationUnit unit)
    {
        _projectUnit = unit;
        Raise(nameof(EffectiveUnit));
        Raise(nameof(InheritedUnit));
    }

    public FlowNodeDefinition? Build() => BuildSettings() is { } node ? CustomLogic.Build(node with { Profile = _node?.Profile, ValveClosed = IsValve && ValveClosed, Cost = BuildCosts(), TimeUnit = UnitIndex == 0 ? null : EffectiveUnit }) : null;

    private FlowNodeDefinition? BuildSettings()
    {
        if (_node is null) return null;
        if (_node is SinkNodeDefinition) return _node;
        if (_node is OperatorPoolNodeDefinition group)
        {
            if (!int.TryParse((OperatorCount ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var size)
                || size is < 1 or > OperatorPoolDefinition.MaxCount)
                throw new ArgumentException($"Cantidad de operarios: escribe un entero entre 1 y {OperatorPoolDefinition.MaxCount:N0}.");
            if (!OperatorsWalk && OperatorDispatch is OperatorDispatchMode.PreemptivePriority or OperatorDispatchMode.PreemptiveTasks)
                throw new ArgumentException("Activa el desplazamiento e indica la velocidad para interrumpir trayectos, o usa Prioridad.");
            return group with
            {
                Pool = new OperatorPoolDefinition(size, OperatorsWalk ? PositiveNumber(WalkSpeed, "Velocidad al caminar (m/s)") : null)
                {
                    ReturnHome = OperatorsWalk && OperatorsReturnHome,
                    Dispatch = OperatorDispatch
                }
            };
        }
        if (_node is TransporterPoolNodeDefinition transporters)
        {
            if (UseAgvBattery) return transporters with { Fleet = BuildFleet() with { Battery = BuildAgvBattery() } };
            if (!int.TryParse((FleetCapacity ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var pieces)
                || pieces is < 1 or > TransporterPoolDefinition.MaxCapacity)
                throw new ArgumentException($"Piezas por viaje: escribe un entero entre 1 y {TransporterPoolDefinition.MaxCapacity:N0}.");
            return transporters with { Fleet = BuildFleet() with { ReturnHome = FleetReturnHome, Capacity = pieces } };
        }
        if (_node is WaypointNodeDefinition waypoint)
            return waypoint with { Routing = waypoint.Routing.With(waypoint.Routing.Rule, Routes.Select(route =>
                new RouteDefinition(route.TargetId) { OneWay = route.OneWay, Exclusive = route.Exclusive })) };
        if (_node is ResourceNodeDefinition resource) return resource with { Resource = BuildResource() };
        var routing = BuildRouting();
        var pull = BuildPull();
        return _node switch
        {
            SourceNodeDefinition source => source with { Source = BuildSource(source.Source), Routing = routing },
            QueueNodeDefinition queue => queue with { Queue = BuildQueue(), Routing = routing, Pull = pull },
            ConveyorNodeDefinition conveyor => conveyor with { Conveyor = BuildBelt(), Routing = routing, Pull = pull },
            StorageNodeDefinition storage => storage with { Storage = BuildStorage(stay: true), Routing = routing, Pull = pull },
            ProcessorNodeDefinition processor => processor with { Processor = new ProcessorDefinition(Service.Build(ServiceLabel))
            {
                TimesByType = TypeTimes.Select(time => new TypeTime(time.Type, time.Editor.Build($"Tiempo del tipo {time.Type}"))).ToArray(),
                Breakdowns = BuildBreakdowns(),
                Setup = HasSetup ? new SetupDefinition(SetupTime.Build("Tiempo de preparación"), SetupModeChoice.Value) : null,
                Batch = BuildBatch(),
                Stages = BuildStages(),
                Assembly = BuildAssembly(),
                Split = BuildSplit(),
                Operators = BuildOperators(),
                Capacity = BuildMachineCapacity(),
                Shifts = HasShifts ? BuildShifts() : null,
                TimeAttribute = BuildTimeAttribute()
            }, Routing = routing, Pull = pull },
            AssignNodeDefinition assign => assign with { Assign = BuildAssign(), Routing = routing },
            WaitNodeDefinition wait => wait with { Wait = BuildWait(), Routing = routing },
            AcquireNodeDefinition acquire => acquire with { Acquire = BuildAcquire(), Routing = routing },
            ReleaseNodeDefinition release => release with { Release = new ReleaseDefinition(ResourceChoice ?? ""), Routing = routing },
            SynchronizeNodeDefinition synchronize => synchronize with { Synchronize = BuildSynchronize(), Routing = routing },
            _ => throw new ArgumentException("El tipo de nodo no es compatible con el inspector.")
        };
    }

    public void RemoveSelectedRoute()
    {
        if (SelectedRoute is null) return;
        Routes.Remove(SelectedRoute);
        SelectedRoute = null;
    }

    private TransporterPoolDefinition BuildFleet()
    {
        if (!int.TryParse((FleetCount ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var count)
            || count is < 1 or > TransporterPoolDefinition.MaxCount)
            throw new ArgumentException($"Cantidad de vehículos: escribe un entero entre 1 y {TransporterPoolDefinition.MaxCount:N0}.");
        return new TransporterPoolDefinition(count, PositiveNumber(FleetSpeed, "Velocidad (m/s)"),
            EditorNumber.Duration(FleetLoad, "Tiempo de carga (s)"), EditorNumber.Duration(FleetUnload, "Tiempo de descarga (s)"));
    }

    private int BuildMachineCapacity()
    {
        if (!int.TryParse((MachineCapacity ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var capacity)
            || capacity is < 1 or > ProcessorDefinition.MaxCapacity)
            throw new ArgumentException($"Piezas a la vez: escribe un entero entre 1 y {ProcessorDefinition.MaxCapacity:N0}.");
        if (capacity > 1 && (HasBatch || HasAssembly || HasSplit))
            throw new ArgumentException("Piezas a la vez: con más de una, la máquina no puede procesar por lotes, ensamblar ni separar. Deja 1 o desmarca esa opción.");
        return capacity;
    }

    private ShiftDefinition BuildShifts()
    {
        var cycle = CycleSeconds(ShiftCycle, "Ciclo (h)");
        return new ShiftDefinition(cycle, ShiftText.Parse(ShiftPeriods, cycle)) { AtEnd = ShiftEndChoice.Value };
    }

    private QueueDefinition BuildQueue()
    {
        var queue = new QueueDefinition(BuildCapacity(), DisciplineChoice.Value)
        {
            ReleaseSize = EditorNumber.Int(ReleaseSize, "Tamaño de grupo"),
            ReleaseWait = string.IsNullOrWhiteSpace(ReleaseWait) ? null : EditorNumber.Duration(ReleaseWait, "Plazo de salida"),
            SortAttribute = DisciplineChoice.Value == QueueDiscipline.Attribute ? SortAttribute.Trim() : null,
            StackItems = StackItems
        };
        queue.Validate();
        return queue;
    }

    /// <summary>
    /// The source as typed. With a table, the hidden first arrival and interval keep their stored values,
    /// so that half-typed fields of the other mode do not get in the way.
    /// </summary>
    private SourceDefinition BuildSource(SourceDefinition stored)
    {
        var count = string.IsNullOrWhiteSpace(Count) ? long.MaxValue : EditorNumber.Count(Count, "Cantidad");
        var priority = EditorNumber.Int(Priority, "Prioridad");
        var types = BuildTypes();
        var attributes = BuildAttributes();
        if (IsSharedArrival)
            return stored with { Count = count, Priority = priority, Types = types, Attributes = attributes,
                TableName = SharedTableName.Trim(), Table = null, Schedule = null };
        if (IsTableArrival)
            return new SourceDefinition(stored.FirstArrivalTime, stored.ArrivalInterval, count, priority)
                { Types = types, Table = BuildArrivalTable(), Attributes = attributes };
        var intervalSource = new SourceDefinition(EditorNumber.Duration(FirstArrival, "Primera llegada"), Arrival.Build("Intervalo entre llegadas"), count, priority)
        {
            Types = types,
            Quantity = EditorNumber.Int(Quantity, "Piezas por llegada"),
            IndependentArrivals = Independent,
            Schedule = HasArrivalSchedule ? BuildArrivalSchedule() : null,
            Attributes = attributes
        };
        intervalSource.Validate();
        return intervalSource;
    }

    private AttributeAssignment[]? BuildAttributes()
    {
        if (Attributes.Count == 0) return null;
        var built = Attributes.Select(attribute => new AttributeAssignment(attribute.Name, attribute.Editor.Build($"Atributo {attribute.Name}"))
        {
            Type = string.IsNullOrWhiteSpace(attribute.Type) ? null : TypeNumber(attribute.Type.Trim(), $"Atributo {attribute.Name} · solo el tipo")
        }).ToArray();
        if (built.GroupBy(attribute => (attribute.Name, attribute.Type)).FirstOrDefault(group => group.Count() > 1) is { } repeated)
            throw new ArgumentException($"Atributos: «{repeated.Key.Name}» está dos veces para las mismas piezas; quita uno o elige un tipo distinto para cada uno.");
        return built;
    }

    private string? BuildTimeAttribute()
    {
        if (!HasTimeAttribute) return null;
        var name = (TimeAttribute ?? "").Trim();
        if (!AttributeAssignment.IsName(name))
            throw new ArgumentException("Multiplicar el tiempo por: escribe el nombre de un atributo que fije una entrada, por ejemplo peso.");
        return name;
    }

    private ShiftDefinition BuildArrivalSchedule()
    {
        var cycle = CycleSeconds(ArrivalCycle, "Ciclo (h)");
        return new ShiftDefinition(cycle, ShiftText.Parse(ArrivalPeriods, cycle, "Horario de llegadas"));
    }

    private ArrivalTable BuildArrivalTable()
    {
        double? cycle = RepeatsTable ? CycleSeconds(TableCycle, "Repetir cada (h)") : null;
        return new ArrivalTable(ArrivalTableText.Parse(ArrivalRows, cycle)) { Cycle = cycle };
    }

    /// <summary>Hours typed in a cycle field, in seconds, up to a year.</summary>
    private static double CycleSeconds(string text, string label)
    {
        var hours = PositiveNumber(text, label);
        if (hours > ShiftDefinition.MaxCycle / 3600)
            throw new ArgumentException($"{label}: como máximo {ShiftDefinition.MaxCycle / 3600:N0} h, un año.");
        return hours * 3600;
    }

    private static string Hours(double seconds) => (seconds / 3600).ToString("0.##", CultureInfo.CurrentCulture);

    private StorageDefinition BuildStorage(bool stay)
    {
        if (!int.TryParse((StorageBays ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var bays)
            || bays is < 1 or > StorageDefinition.MaxBays)
            throw new ArgumentException($"Bahías: escribe un entero entre 1 y {StorageDefinition.MaxBays:N0}.");
        if (!int.TryParse((StorageLevels ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var levels)
            || levels is < 1 or > StorageDefinition.MaxLevels)
            throw new ArgumentException($"Niveles: escribe un entero entre 1 y {StorageDefinition.MaxLevels:N0}.");
        return new StorageDefinition(bays, levels, stay && HasMinimumStay ? MinimumStay.Build("Estancia mínima") : null)
        { Picking = stay && StorageByOrder ? StoragePickPlan : null };
    }

    private ConveyorDefinition BuildBelt()
    {
        var length = PositiveNumber(BeltLength, "Largo (m)");
        var speed = PositiveNumber(BeltSpeed, "Velocidad (m/s)");
        var spacing = PositiveNumber(BeltSpacing, "Espacio entre piezas (m)");
        if (spacing > length) throw new ArgumentException("Espacio entre piezas: no puede superar el largo.");
        if (Math.Floor(length / spacing) + 1 > ConveyorDefinition.MaxCapacity)
            throw new ArgumentException($"En una cinta caben como máximo {ConveyorDefinition.MaxCapacity:N0} piezas: aumenta el espacio entre piezas o acorta el largo.");
        var belt = new ConveyorDefinition(length, speed, spacing) { Checkpoints = _beltCheckpoints };
        belt.ValidateCheckpoints();
        return belt;
    }

    private static double PositiveNumber(string text, string label)
    {
        var value = EditorNumber.Time(text, label);
        if (value <= 0) throw new ArgumentException($"{label}: escriba un número mayor que cero.");
        return value;
    }

    private int? BuildCapacity()
    {
        if (Unlimited) return null;
        var capacity = EditorNumber.Int(Capacity, "Capacidad");
        if (capacity <= 0) throw new ArgumentException("Capacidad: escriba un entero mayor que cero o active Sin límite.");
        return capacity;
    }

    private RoutingDefinition BuildRouting()
    {
        var rule = RoutingChoice.Value;
        if (!Enum.IsDefined(rule)) throw new ArgumentException("Seleccione una regla de destino válida.");
        if (rule == RoutingRule.ByOutput)
        {
            if (!HasSplit || !UnpackContainer && BuildSplit() is not { OutputType: null, Count: >= 2 })
                throw new ArgumentException("Para separar salidas, desempaca una caja o genera copias conservando el original.");
            if (Routes.Count > 2) throw new ArgumentException("Conserva solo dos destinos para separar las salidas.");
        }
        if (rule == RoutingRule.Fixed && Routes.Count > 1)
            throw new ArgumentException("Destino fijo: conserve un solo destino o seleccione otra regla.");
        var routes = Routes.Select(route =>
        {
            var definition = new RouteDefinition(route.TargetId, EditorNumber.Time(route.Weight, $"Peso de {route.TargetId}"),
                rule == RoutingRule.ByType ? RouteType(route) : null);
            return rule == RoutingRule.ByAttribute
                ? ConditionText.Read(definition, route.Condition, $"Condición de la conexión a {route.TargetId}")
                : definition;
        }).ToArray();
        if (rule == RoutingRule.ByAttribute && routes.Count(route => !route.HasCondition) > 1)
            throw new ArgumentException("Según atributo: solo una conexión puede quedar sin condición, la de «en otro caso». Escribe una condición en las demás.");
        if (rule == RoutingRule.ByType)
        {
            if (routes.GroupBy(route => route.Type).FirstOrDefault(group => group.Count() > 1) is { } repeated)
                throw new ArgumentException(repeated.Key is { } type
                    ? $"Según tipo: el tipo {type} está en más de una conexión."
                    : "Según tipo: solo una conexión puede quedar sin tipo (la de los demás tipos).");
        }
        if ((rule is RoutingRule.Weighted or RoutingRule.RandomAvailable) && routes.Length > 0)
        {
            var total = routes.Sum(route => route.Weight);
            if (!double.IsFinite(total) || total <= 0)
                throw new ArgumentException("Pesos: use al menos un peso mayor que cero y reduzca los valores si su suma es demasiado grande.");
        }
        if (!Enum.IsDefined(DisciplineChoice.Value)) throw new ArgumentException("Seleccione una disciplina de cola válida.");
        var carried = UsesTransporter && CanUseTransporter;
        if (carried && (Transporter is null || !TransporterGroups.Contains(Transporter)))
            throw new ArgumentException("Usar transportador: elige un grupo de vehículos o de operarios que caminen.");
        return new RoutingDefinition(rule, routes)
        {
            TransporterId = carried ? Transporter : null,
            Expression = BuildConnectionExpression()
        };
    }

    private BatchDefinition? BuildBatch()
    {
        if (!HasBatch) return null;
        if (!int.TryParse((BatchSize ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var size) || size < 1)
            throw new ArgumentException("Piezas por lote: escribe un entero mayor o igual a 1.");
        double? wait = string.IsNullOrWhiteSpace(BatchMaxWait) ? null : EditorNumber.Duration(BatchMaxWait.Trim(), "Espera máxima del lote");
        return new BatchDefinition(size, wait);
    }

    private AssemblyDefinition? BuildAssembly()
    {
        if (!HasAssembly) return null;
        const string label = "Receta";
        var entries = (AssemblyRecipe ?? "").Split([';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (entries.Length == 0) throw new ArgumentException($"{label}: escribe al menos una pieza como tipo:cantidad, por ejemplo 1:1; 2:4.");
        var parts = new PartCount[entries.Length];
        for (var i = 0; i < entries.Length; i++)
        {
            var fields = entries[i].Split(':', StringSplitOptions.TrimEntries);
            if (fields.Length > 2)
                throw new ArgumentException($"{label}: escribe tipo:cantidad separados por punto y coma, por ejemplo 1:1; 2:4.");
            var type = TypeNumber(fields[0], label);
            var count = 1;
            if (fields.Length == 2 && (!int.TryParse(fields[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out count) || count < 1))
                throw new ArgumentException($"{label}: la cantidad del tipo {type} debe ser un entero mayor o igual a 1.");
            var origin = Ingredients.ElementAtOrDefault(i)?.Origin?.Trim();
            if (!string.IsNullOrEmpty(origin) && !Origins.Contains(origin))
                throw new ArgumentException($"Conecta «{origin}» o corrige la entrada en la receta.");
            parts[i] = new PartCount(type, count) { Origin = string.IsNullOrEmpty(origin) ? null : origin };
        }
        if (parts.GroupBy(part => part.Type).FirstOrDefault(group => group.Count() > 1 &&
            (group.Any(p => p.Origin is null) || group.Select(p => p.Origin).Distinct().Count() != group.Count())) is { } repeated)
            throw new ArgumentException($"{label}: el tipo {repeated.Key} está repetido.");
        if (parts.Sum(part => (long)part.Count) > AssemblyDefinition.MaxParts)
            throw new ArgumentException($"{label}: una receta lleva como máximo {AssemblyDefinition.MaxParts:N0} piezas.");
        var output = TypeNumber((AssemblyOutput ?? "").Trim(), "Tipo resultante");
        if (PackIntoContainer && (parts.Length < 2 || !parts.Any(part => part.Type == output && part.Count == 1)))
            throw new ArgumentException("Empacar requiere un contenedor vacío del tipo indicado y piezas de otro tipo.");
        return new AssemblyDefinition(output, parts) { KeepParts = KeepParts, PackIntoContainer = PackIntoContainer };
    }

    private OperatorUse? BuildOperators()
    {
        if (!HasOperators) return null;
        if (OperatorGroup is null || !_groupSizes.TryGetValue(OperatorGroup, out var size))
            throw new ArgumentException("Necesita operario: elige un grupo. Agrega un grupo de operarios desde la paleta si aún no hay.");
        if (!int.TryParse((OperatorsNeeded ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) || count < 1)
            throw new ArgumentException("Operarios que necesita: escribe un entero mayor o igual a 1.");
        if (count > size) throw new ArgumentException($"Operarios que necesita: pides {count} y «{OperatorGroup}» solo tiene {size}.");
        if (OperatorModeChoice.Value == OperatorMode.Setup && !HasSetup)
            throw new ArgumentException("Necesita operario: «Para preparar» requiere activar «Tiene preparación».");
        return new OperatorUse(OperatorGroup, count, OperatorModeChoice.Value) { Priority = EditorNumber.Int(OperatorPriority, "Prioridad de la máquina") };
    }

    private SplitDefinition? BuildSplit()
    {
        if (!HasSplit) return null;
        if (UnpackContainer) return new SplitDefinition(1)
        {
            UnpackContainer = true, ReverseOrder = Reverse,
            UnpackLimit = string.IsNullOrWhiteSpace(UnpackLimit) ? null : EditorNumber.Int(UnpackLimit, "Piezas por retirar")
        };
        if (!int.TryParse((SplitCount ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var count)
            || count < 1 || count > SplitDefinition.MaxCount)
            throw new ArgumentException($"Piezas que salen: escribe un entero entre 1 y {SplitDefinition.MaxCount:N0}.");
        int? type = string.IsNullOrWhiteSpace(SplitOutput) ? null : TypeNumber(SplitOutput.Trim(), "Tipo resultante");
        return new SplitDefinition(count, type);
    }

    private BreakdownDefinition? BuildBreakdowns()
    {
        if (!HasBreakdowns) return null;
        const string label = "Tiempo entre averías";
        var failures = Failures.Build(label);
        if (failures is ConstantDistribution { Value: <= 0 })
            throw new ArgumentException($"{label}: un tiempo constante debe ser mayor que cero.");
        return new BreakdownDefinition(failures, Repair.Build("Tiempo de reparación"));
    }

    private TypeShare[]? BuildTypes()
    {
        const string label = "Tipos de entidad";
        var entries = (EntityTypes ?? "").Split([';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (entries.Length == 0) return null;
        var shares = new TypeShare[entries.Length];
        for (var i = 0; i < entries.Length; i++)
        {
            var parts = entries[i].Split(':', StringSplitOptions.TrimEntries);
            if (parts.Length > 2 || (parts.Length == 1 && entries.Length > 1))
                throw new ArgumentException($"{label}: escribe tipo:peso separados por punto y coma, por ejemplo 1:3; 2:1.");
            var type = TypeNumber(parts[0], label);
            var weight = parts.Length == 2 ? EditorNumber.Time(parts[1], $"{label} · peso del tipo {type}") : 1;
            shares[i] = new TypeShare(type, weight);
        }
        if (shares.GroupBy(share => share.Type).FirstOrDefault(group => group.Count() > 1) is { } repeated)
            throw new ArgumentException($"{label}: el tipo {repeated.Key} está repetido.");
        var total = shares.Sum(share => share.Weight);
        if (!double.IsFinite(total) || total <= 0)
            throw new ArgumentException($"{label}: al menos un peso debe ser mayor que cero.");
        return shares;
    }

    private static int? RouteType(RouteViewModel route) =>
        string.IsNullOrWhiteSpace(route.Type) ? null : TypeNumber(route.Type.Trim(), $"Tipo de la conexión a {route.TargetId}");

    private static int TypeNumber(string text, string label)
    {
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var type) || type < 1)
            throw new ArgumentException($"{label}: cada tipo es un entero mayor o igual a 1.");
        return type;
    }

    private void AddTypeTime()
    {
        int type;
        try { type = TypeNumber((NewTimeType ?? "").Trim(), "Tipo"); }
        catch (ArgumentException) { TypeTimeError = "Escribe un tipo: un entero mayor o igual a 1."; return; }
        if (TypeTimes.Any(time => time.Type == type)) { TypeTimeError = $"El tipo {type} ya tiene su propio tiempo."; return; }
        TypeTimeError = "";
        var editor = CreateTypeTime(type).Editor;
        try { editor.Load(Service.Build("Tiempo de proceso")); }
        catch (ArgumentException) { editor.Load(new ConstantDistribution(1)); }
        MarkDirty();
    }

    private TypeTimeViewModel CreateTypeTime(int type)
    {
        TypeTimeViewModel? created = null;
        created = new TypeTimeViewModel(type, () => RemoveTypeTime(created!));
        created.Editor.PropertyChanged += (_, _) => MarkDirty();
        var index = 0;
        while (index < TypeTimes.Count && TypeTimes[index].Type < type) index++;
        TypeTimes.Insert(index, created);
        return created;
    }

    private void RemoveTypeTime(TypeTimeViewModel time)
    {
        if (TypeTimes.Remove(time)) MarkDirty();
    }

    private void AddAttribute()
    {
        var name = (NewAttributeName ?? "").Trim();
        if (!AttributeAssignment.IsName(name))
        {
            AttributeError = $"El nombre empieza con una letra y usa letras, números o _, hasta {AttributeAssignment.MaxName} caracteres: peso, largo_cm.";
            return;
        }
        if (ExpressionParser.IsReserved(name))
        {
            AttributeError = $"«{name}» es una palabra reservada. Elige otro nombre.";
            return;
        }
        AttributeError = "";
        CreateAttribute(name, null).Editor.Load(new ConstantDistribution(1));
        MarkDirty();
    }

    private AttributeViewModel CreateAttribute(string name, int? type)
    {
        AttributeViewModel? created = null;
        created = new AttributeViewModel(name, type, () => { if (Attributes.Remove(created!)) MarkDirty(); });
        created.Editor.PropertyChanged += (_, _) => MarkDirty();
        created.PropertyChanged += (_, _) => MarkDirty();
        Attributes.Add(created);
        return created;
    }

    private void RoutesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (var route in _observedRoutes.Where(route => !Routes.Contains(route)).ToArray())
        { route.PropertyChanged -= RouteChanged; _observedRoutes.Remove(route); }
        foreach (var route in Routes)
            if (_observedRoutes.Add(route)) route.PropertyChanged += RouteChanged;
        Raise(nameof(OutputSummary));
        for (var index = 0; index < Routes.Count; index++) Routes[index].Number = index + 1;
        MarkDirty();
    }
    private void RouteChanged(object? sender, PropertyChangedEventArgs e) => MarkDirty();
    private void MarkDirty() { if (!_loading && HasNode) { IsDirty = true; PreviewText = ""; } }
    private void Edit<T>(ref T field, T value, [CallerMemberName] string? name = null)
    { if (Set(ref field, value, name)) MarkDirty(); }
    private static string Format(double value) => value.ToString("R", CultureInfo.InvariantCulture);
}
