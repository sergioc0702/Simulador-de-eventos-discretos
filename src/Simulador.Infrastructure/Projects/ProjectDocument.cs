using Simulador.Model;
using Simulador.Model.Expressions;
using System.Text.Json.Serialization;

namespace Simulador.Infrastructure.Projects;

// Versioned wire types are separate from domain records.
internal sealed class ProjectDocument
{
    public required string Format { get; init; }
    public required int Version { get; init; }
    public required string Name { get; init; }
    public required RunDocument Run { get; init; }
    /// <summary>Version 4: names, colours and priorities of entity types; omitted when there are none.</summary>
    public EntityTypeDocument[]? Types { get; init; }
    public ModelParameterDocument[]? Parameters { get; init; }
    public ModelVariantDocument[]? Variants { get; init; }
    /// <summary>Version 10: free values read as <c>parametro.nombre</c>; omitted when there are none.</summary>
    public GlobalDocument[]? Globals { get; init; }
    /// <summary>Version 10; omitted when there are none.</summary>
    public MilestoneDocument[]? Milestones { get; init; }
    /// <summary>Version 10: the user's measures; omitted when there are none.</summary>
    public MeasureDocument[]? Measures { get; init; }
    public ProcessFlowDocument[]? ProcessFlows { get; init; }
    public GlobalTableDocument[]? Tables { get; init; }
    public SavedExperimentDocument[]? Experiments { get; init; }
    public required NodeDocument[] Nodes { get; init; }
    public LayoutDocument[]? Layout { get; init; }
    public DashboardDocument? Dashboard { get; init; }
    public PlanDocument? Plan { get; init; }
}

internal sealed record GlobalTableDocument(string Name, double[][] Rows);

internal sealed class GlobalDocument
{
    public required string Name { get; init; }
    public required double Value { get; init; }
}

internal sealed class MilestoneDocument
{
    public required string Name { get; init; }
    public required string From { get; init; }
    public required string To { get; init; }
}

internal sealed class MeasureDocument
{
    public required string Name { get; init; }
    public required string Expression { get; init; }
    /// <summary>Omitted when the measure has no direction.</summary>
    public Application.MeasureGoal? Goal { get; init; }
}

internal sealed class ModelVariantDocument
{
    public required string Name { get; init; }
    public required Dictionary<string, double> Values { get; init; }
}

internal sealed class ModelParameterDocument
{
    public required string Name { get; init; }
    public required string NodeId { get; init; }
    public required Application.ModelParameterField Field { get; init; }
    public string? Group { get; init; }
    public string? Description { get; init; }
}

internal sealed class EntityTypeDocument
{
    public required int Type { get; init; }
    public required string Name { get; init; }
    public string? Color { get; init; }
    public int? Priority { get; init; }
}

internal sealed class AttributeDocument
{
    public required string Name { get; init; }
    /// <summary>Omitted when every part of the source gets the attribute.</summary>
    public int? Type { get; init; }
    public required DistributionDocument Value { get; init; }
}

internal sealed class ConditionDocument
{
    public required string Attribute { get; init; }
    public required Comparison Comparison { get; init; }
    public required double Value { get; init; }
}

internal sealed class LayoutDocument
{
    public required string NodeId { get; init; }
    public required double X { get; init; }
    public required double Y { get; init; }
}

internal sealed class CalendarDocument
{
    public required DateTimeOffset Start { get; init; }
    public DateOnly[]? Holidays { get; init; }
    public WeeklyShiftDocument[]? Shifts { get; init; }
    public FailureProfileDocument[]? Failures { get; init; }
}

internal sealed class WeeklyShiftDocument
{
    public required string Name { get; init; }
    public required WeeklyPeriodDocument[] Periods { get; init; }
    public required string[] Machines { get; init; }
    public ShiftEnd? AtEnd { get; init; }
}

internal sealed class WeeklyPeriodDocument
{
    public required DayOfWeek Day { get; init; }
    public required double Start { get; init; }
    public required double End { get; init; }
}

internal sealed class FailureProfileDocument
{
    public required string Name { get; init; }
    public required string FromMachine { get; init; }
    public required string[] Machines { get; init; }
}

internal sealed class RunDocument
{
    public DurationUnit? TimeUnit { get; init; }
    public bool? ClockAsDuration { get; init; }
    public CalendarDocument? Calendar { get; init; }
    public required double Horizon { get; init; }
    public required int Seed { get; init; }
    public required int MaxEventsAtSameTime { get; init; }
    public required int MaxTransfersAtSameTime { get; init; }
    /// <summary>Version 4; omitted when 0.</summary>
    public double? WarmUp { get; init; }
    /// <summary>Version 4; omitted when 1.</summary>
    public int? Replications { get; init; }
}

internal sealed class NodeDocument
{
    public required string Id { get; init; }
    public required FlowNodeKind Kind { get; init; }
    public SourceDocument? Source { get; init; }
    public QueueDocument? Queue { get; init; }
    public ProcessorDocument? Processor { get; init; }
    public OperatorPoolDocument? Operators { get; init; }
    public ConveyorDocument? Conveyor { get; init; }
    /// <summary>Version 4.</summary>
    public TransporterPoolDocument? Transporters { get; init; }
    /// <summary>Version 4.</summary>
    public StorageDocument? Storage { get; init; }
    /// <summary>Version 5: logic blocks and resources.</summary>
    public AssignDocument? Assign { get; init; }
    public WaitDocument? Wait { get; init; }
    public ResourceDocument? Resource { get; init; }
    public AcquireDocument? Acquire { get; init; }
    public ReleaseDocument? Release { get; init; }
    public SynchronizeDocument? Synchronize { get; init; }
    public RoutingDocument? Routing { get; init; }
    public PullDocument? Pull { get; init; }
    public CostDocument? Cost { get; init; }
    public FlowProfile? Profile { get; init; }
    public bool? ValveClosed { get; init; }
    public DurationUnit? TimeUnit { get; init; }
    public LabelDocument[]? Labels { get; init; }
    public TriggerDocument? Triggers { get; init; }
}

internal sealed class LabelDocument
{
    public required string Name { get; init; }
    public required double Value { get; init; }
}

internal sealed class TriggerDocument
{
    public LifecycleTriggerDocument[]? Lifecycle { get; init; }
    public TriggerTimerDocument? Timer { get; init; }
    public string? ReceiveInto { get; init; }
    public required string[] Enter { get; init; }
    public required string[] BeforeExit { get; init; }
}

internal sealed class LifecycleTriggerDocument
{
    public required TriggerMoment Moment { get; init; }
    public required string[] Statements { get; init; }
}

internal sealed class TriggerTimerDocument
{
    public required double First { get; init; }
    public double? Repeat { get; init; }
}

internal sealed class AssignDocument
{
    /// <summary>Omitted when the block only routes or changes the type.</summary>
    public ChangeDocument[]? Changes { get; init; }
    public int? NewType { get; init; }
}

internal sealed class ChangeDocument
{
    public required string Name { get; init; }
    public required ChangeOperation Operation { get; init; }
    /// <summary>Omitted when every part gets the change.</summary>
    public int? Type { get; init; }
    public required DistributionDocument Value { get; init; }
}

internal sealed class WaitDocument
{
    public required WaitRule Rule { get; init; }
    public required int Count { get; init; }
    /// <summary>The element «until below» watches; omitted for groups.</summary>
    public string? Watched { get; init; }
    /// <summary>Omitted when the line has no limit.</summary>
    public int? Capacity { get; init; }
}

internal sealed class ResourceDocument
{
    public ResourceDispatch? Dispatch { get; init; }
    public required int Count { get; init; }
}

internal sealed class AcquireDocument
{
    public required string Resource { get; init; }
    public required int Units { get; init; }
    public int? Capacity { get; init; }
}

internal sealed class ReleaseDocument
{
    public required string Resource { get; init; }
}

internal sealed class SynchronizeDocument
{
    /// <summary>Omitted when one part of each input goes, whatever its attributes.</summary>
    public string? MatchAttribute { get; init; }
}

internal sealed class StorageDocument
{
    public required int Bays { get; init; }
    public required int Levels { get; init; }
    /// <summary>A v3 distribution; omitted when parts may leave as soon as they arrive.</summary>
    public DistributionDocument? MinimumStay { get; init; }
    public StorageOrderDefinition[]? Orders { get; init; }
}

internal sealed class TransporterPoolDocument
{
    public required int Count { get; init; }
    public required double Speed { get; init; }
    public required double LoadTime { get; init; }
    public required double UnloadTime { get; init; }
    /// <summary>True when free vehicles go back to the group; omitted when they stay where they are.</summary>
    public bool? ReturnHome { get; init; }
    /// <summary>Parts per trip; omitted when 1.</summary>
    public int? Capacity { get; init; }
    public AgvBatteryDefinition? Battery { get; init; }
}

internal sealed class ConveyorDocument
{
    public required double Length { get; init; }
    public required double Speed { get; init; }
    public required double Spacing { get; init; }
    public ConveyorCheckpoint[]? Checkpoints { get; init; }
}

internal sealed class OperatorPoolDocument
{
    public OperatorDispatchMode? Dispatch { get; init; }
    public required int Count { get; init; }
    /// <summary>Metres per second when the operators walk; omitted when they do not.</summary>
    public double? WalkSpeed { get; init; }
    /// <summary>True when free operators walk back to the group; omitted when they stay where they are.</summary>
    public bool? ReturnHome { get; init; }
}

internal sealed class OperatorUseDocument
{
    public required string PoolId { get; init; }
    public required int Count { get; init; }
    public required OperatorMode Mode { get; init; }
}

internal sealed class SourceDocument
{
    public int? Quantity { get; init; }
    public bool? IndependentArrivals { get; init; }
    public required double FirstArrivalTime { get; init; }
    public required DistributionDocument ArrivalInterval { get; init; }
    public required long Count { get; init; }
    public required int Priority { get; init; }
    public TypeShareDocument[]? Types { get; init; }
    /// <summary>Periods in which arrivals happen; omitted when they can happen at any time.</summary>
    public ScheduleDocument? Schedule { get; init; }
    /// <summary>Arrivals at set times; omitted when the source arrives by interval.</summary>
    public string? TableName { get; init; }
    public ArrivalTableDocument? Table { get; init; }
    /// <summary>Version 4: numeric attributes each part gets when it is made; omitted when there are none.</summary>
    public AttributeDocument[]? Attributes { get; init; }
}

internal sealed class ScheduleDocument
{
    public required double Cycle { get; init; }
    public required WorkPeriodDocument[] Periods { get; init; }
}

internal sealed class ArrivalTableDocument
{
    public required ArrivalRowDocument[] Rows { get; init; }
    /// <summary>Seconds after which the table repeats; omitted when it runs once.</summary>
    public double? Cycle { get; init; }
}

internal sealed class ArrivalRowDocument
{
    public required double Time { get; init; }
    public required int Quantity { get; init; }
    /// <summary>Omitted when the parts take the source's type mix.</summary>
    public int? Type { get; init; }
}

internal sealed class TypeShareDocument
{
    public required int Type { get; init; }
    public required double Weight { get; init; }
}

internal sealed class TypeTimeDocument
{
    public required int Type { get; init; }
    public required DistributionDocument Time { get; init; }
}

internal sealed class QueueDocument
{
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required int? Capacity { get; init; }
    public int? ReleaseSize { get; init; }
    public double? ReleaseWait { get; init; }
    public string? SortAttribute { get; init; }
    public bool? StackItems { get; init; }
    public required QueueDiscipline Discipline { get; init; }
}

internal sealed class ProcessingStageDocument
{
    public string? OnStart { get; init; }
    public string? OnFinish { get; init; }
    public OperatorUseDocument? Team { get; init; }
    public bool? Automatic { get; init; }
    public int? Priority { get; init; }
    public required string Name { get; init; }
    public required DistributionDocument Time { get; init; }
}

internal sealed class ProcessorDocument
{
    public StationRole? Role { get; init; }
    public ProcessingStageDocument[]? Stages { get; init; }
    public required DistributionDocument ProcessingTime { get; init; }
    public TypeTimeDocument[]? TimesByType { get; init; }
    public BreakdownDocument? Breakdowns { get; init; }
    public SetupDocument? Setup { get; init; }
    public BatchDocument? Batch { get; init; }
    public AssemblyDocument? Assembly { get; init; }
    public SplitDocument? Split { get; init; }
    public int? OperatorPriority { get; init; }
    public OperatorUseDocument? Operators { get; init; }
    /// <summary>Version 4: entities worked on at once; omitted when 1.</summary>
    public int? Capacity { get; init; }
    /// <summary>Version 4: the work periods; omitted when the machine is always available.</summary>
    public ShiftsDocument? Shifts { get; init; }
    /// <summary>Version 4: the attribute the time is multiplied by; omitted when it is not.</summary>
    public string? TimeAttribute { get; init; }
}

/// <summary>Seconds: the cycle and each period's start and end within it.</summary>
internal sealed class ShiftsDocument
{
    public bool? Repeats { get; init; }
    public required double Cycle { get; init; }
    public required WorkPeriodDocument[] Periods { get; init; }
    /// <summary>Omitted when work under way finishes at the end of a period.</summary>
    public ShiftEnd? AtEnd { get; init; }
}

internal sealed class WorkPeriodDocument
{
    public required double Start { get; init; }
    public required double End { get; init; }
}

internal sealed class AssemblyDocument
{
    public bool? KeepParts { get; init; }
    public bool? PackIntoContainer { get; init; }
    public required int OutputType { get; init; }
    public required PartCountDocument[] Parts { get; init; }
}

internal sealed class PartCountDocument
{
    public string? Origin { get; init; }
    public required int Type { get; init; }
    public required int Count { get; init; }
}

internal sealed class SplitDocument
{
    public int? UnpackLimit { get; init; }
    public bool? ReverseOrder { get; init; }
    public bool? UnpackContainer { get; init; }
    public required int Count { get; init; }
    public int? OutputType { get; init; }
}

internal sealed class BatchDocument
{
    public required int Size { get; init; }
    public double? MaxWait { get; init; }
}

internal sealed class SetupDocument
{
    public required SetupMode Mode { get; init; }
    public required DistributionDocument Time { get; init; }
}

internal sealed class BreakdownDocument
{
    public required DistributionDocument TimeBetweenFailures { get; init; }
    public required DistributionDocument RepairTime { get; init; }
}

internal sealed class RoutingDocument
{
    public required RoutingRule Rule { get; init; }
    public required RouteDocument[] Routes { get; init; }
    public string? Expression { get; init; }
    /// <summary>Version 4: the transporter group that carries what the element sends.</summary>
    public string? Transporter { get; init; }
}

internal sealed class CostDocument
{
    public double? PerHourWorking { get; init; }
    public double? PerHourIdle { get; init; }
    public double? PerPart { get; init; }
    public double? PerPartHour { get; init; }
    public double? PerMetre { get; init; }
}

internal sealed class PullDocument
{
    public required PullRule Rule { get; init; }
    public string? Requirement { get; init; }
    public string? Value { get; init; }
}

internal sealed class RouteDocument
{
    public required string TargetId { get; init; }
    public required double Weight { get; init; }
    public int? Type { get; init; }
    public bool? OneWay { get; init; }
    public bool? Exclusive { get; init; }
    /// <summary>Version 4, by-attribute routing only; omitted on the route taken otherwise.</summary>
    public ConditionDocument? Condition { get; init; }
    public string? ConditionText { get; init; }
}

internal sealed record DashboardDocument(CardDocument[] Cards, string[] Pins)
{
    public string[]? Tabs { get; init; }
}
internal sealed record CardDocument(string NodeId, string Metric, string Title, bool Missing)
{
    public string? Tab { get; init; }
    public Simulador.Application.DashboardChart? Chart { get; init; }
    public int? Height { get; init; }
}
