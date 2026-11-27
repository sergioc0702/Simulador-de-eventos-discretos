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
    public double EmptyTime { get; init; }
    public double FullTime { get; init; }
    public double IdleTime { get; init; }
}

public sealed record NetworkSnapshot(double Time, long CreatedCount, long CompletedCount,
    IReadOnlyList<NodeSnapshot> Nodes, bool IsStalled)
{
    public NetworkStatistics Statistics { get; init; }
    public bool IsFaulted { get; init; }
}
