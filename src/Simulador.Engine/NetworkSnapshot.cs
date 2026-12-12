using Simulador.Model;

namespace Simulador.Engine;

public readonly record struct NodeSnapshot(
    string Id, FlowNodeKind Kind, int Content, bool IsProcessing, bool IsBlocked,
    long ReceivedCount, long DepartedCount, long? CurrentEntityId, long? LastDepartedEntityId,
    long? LastReceivedEntityId, double BusyTime = 0, double BlockedTime = 0, double Utilization = 0,
    double MeanWaitingTime = 0, double MeanTimeInSystem = 0)
{
    public double MeanContent { get; init; }
    public int MaxContent { get; init; }
    public IReadOnlyDictionary<string, double>? Labels { get; init; }
    public double EmptyTime { get; init; }
    public double FullTime { get; init; }
    /// <summary>Queues with a capacity and conveyors: no room for another entity now.</summary>
    public bool IsFull { get; init; }
    public double IdleTime { get; init; }
    /// <summary>Machines only: in repair now, total time in repair and failures so far.</summary>
    public bool IsDown { get; init; }
    public double DownTime { get; init; }
    public long FailureCount { get; init; }
    /// <summary>A machine with shifts outside its work periods.</summary>
    public bool IsOffShift { get; init; }
    /// <summary>Clock time outside the work periods, whatever the machine was doing.</summary>
    public double OffShiftTime { get; init; }
    /// <summary>Machines only: preparing now, total preparation time and preparations so far.</summary>
    public bool IsSettingUp { get; init; }
    public double SetupTime { get; init; }
    public long SetupCount { get; init; }
    /// <summary>Machines only: waiting to complete a batch now, total time doing so and batches processed.</summary>
    public bool IsCollecting { get; init; }
    public double CollectingTime { get; init; }
    public int ReadyToLeave { get; init; }
    public double? BatchDeadline { get; init; }
    public long BatchCount { get; init; }
    /// <summary>Parts whose processing finished, including parts in a batch and those still blocked at the machine.</summary>
    public long ProcessedCount { get; init; }
    /// <summary>Machines only: collects the parts of an assembly recipe rather than a batch.</summary>
    public bool Assembles { get; init; }
    /// <summary>Machines only: waiting for operators now and total time doing so.</summary>
    public bool IsWaitingOperator { get; init; }
    public double OperatorWaitTime { get; init; }
    /// <summary>Operator and transporter groups: requests waiting for a free operator or vehicle.</summary>
    public int WaitingRequests { get; init; }
    /// <summary>Elements that send with transporters: the front entity waits for a vehicle now, and total time doing so.</summary>
    public bool IsWaitingTransport { get; init; }
    /// <summary>Logic blocks: the front part waits for its condition (wait), free units (take) or its partners (synchronize).</summary>
    public bool IsWaitingCondition { get; init; }
    public double TransportWaitTime { get; init; }
    /// <summary>Transporter groups only: loaded rounds finished, metres travelled and vehicle-seconds per activity.</summary>
    public long Trips { get; init; }
    /// <summary>Transporter groups: parts delivered (a trip may carry several).</summary>
    public long CarriedCount { get; init; }
    public double Distance { get; init; }
    public double EmptyTravelTime { get; init; }
    public double LoadedTravelTime { get; init; }
    public double HandlingTime { get; init; }
    public double VehicleWaitTime { get; init; }
    /// <summary>Transporter groups that go home: vehicle-seconds going back to the group, neither busy nor idle.</summary>
    public double ReturnTime { get; init; }
    public double? BatteryPercent { get; init; }
    public int ChargingVehicles { get; init; }
    public int WaitingForCharger { get; init; }
    /// <summary>Machines only: the operators it waits for are walking to it.</summary>
    public bool IsOperatorComing { get; init; }
    /// <summary>Operator groups that walk: operator-seconds walking (metres are in <see cref="Distance"/>).</summary>
    public double WalkTime { get; init; }
    /// <summary>Storages: parts whose minimum stay is over, and mean time from entering to leaving.</summary>
    public int ReadyCount { get; init; }
    public double MeanStayTime { get; init; }
}

public sealed record NetworkSnapshot(double Time, long CreatedCount, long CompletedCount,
    IReadOnlyList<NodeSnapshot> Nodes, bool IsStalled)
{
    public NetworkStatistics Statistics { get; init; }
    public bool IsFaulted { get; init; }
    /// <summary>Per entity type, ascending. Empty when no entity was created.</summary>
    public IReadOnlyList<TypeStatistics> Types { get; init; } = [];
    /// <summary>Entities that appeared by assembling or splitting, and entities absorbed by them.</summary>
    public long GeneratedCount { get; init; }
    public long ConsumedCount { get; init; }
    /// <summary>One entry per milestone of the network, in its order; empty without milestones.</summary>
    public IReadOnlyList<MilestoneStatistics> Milestones { get; init; } = [];
}

/// <summary>Milestones reached so far and the sum of their durations; both only grow, so windows subtract them.</summary>
public readonly record struct MilestoneStatistics(string Name, long Count, double TotalDuration)
{
    /// <summary>NaN until the milestone is reached once.</summary>
    public double MeanDuration => Count == 0 ? double.NaN : TotalDuration / Count;
}

/// <summary>
/// Counts and completed-entity means of one entity type. Created includes entities of this type
/// made by assembling or splitting; in the system = created − completed − consumed.
/// </summary>
public readonly record struct TypeStatistics(int Type, long CreatedCount, long CompletedCount, long WorkInProcess,
    double MeanTimeInSystem, double MeanWaitingTime)
{
    public long ConsumedCount { get; init; }
}
