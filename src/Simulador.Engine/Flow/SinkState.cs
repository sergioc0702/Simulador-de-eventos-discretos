using Simulador.Model;

namespace Simulador.Engine.Flow;

internal sealed class SinkState(NetworkRun run, SinkNodeDefinition definition) : NodeState(run, definition, FlowNodeKind.Sink)
{
    private double _meanWaitingTime;
    private double _meanTimeInSystem;
    internal override int Content => 0;
    internal override bool CanReceive => true;
    internal override FlowEntity? Peek() => null;
    protected override FlowEntity Remove() => throw new InvalidOperationException("Sinks cannot transfer entities.");

    protected override void Store(FlowEntity entity)
    {
        _meanWaitingTime += (entity.WaitingTime - _meanWaitingTime) / ReceivedCount;
        _meanTimeInSystem += ((Run.Now - entity.CreatedAt) - _meanTimeInSystem) / ReceivedCount;
        Run.RecordExit(entity);
    }

    internal override NodeSnapshot Snapshot() => base.Snapshot() with
    {
        MeanWaitingTime = _meanWaitingTime,
        MeanTimeInSystem = _meanTimeInSystem
    };
}
