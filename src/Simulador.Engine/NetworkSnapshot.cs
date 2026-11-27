using Simulador.Model;

namespace Simulador.Engine;

public readonly record struct NodeSnapshot(
    string Id, FlowNodeKind Kind, int Content, bool IsProcessing, bool IsBlocked,
    long ReceivedCount, long DepartedCount, long? CurrentEntityId, long? LastDepartedEntityId,
    long? LastReceivedEntityId, double BusyTime = 0, double BlockedTime = 0, double Utilization = 0,
    double MeanWaitingTime = 0, double MeanTimeInSystem = 0);

public sealed record NetworkSnapshot(double Time, long CreatedCount, long CompletedCount,
    IReadOnlyList<NodeSnapshot> Nodes, bool IsStalled);
