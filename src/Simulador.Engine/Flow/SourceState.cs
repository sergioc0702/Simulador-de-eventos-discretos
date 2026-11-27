using Simulador.Model;

namespace Simulador.Engine.Flow;

internal sealed class SourceState : NodeState
{
    private readonly SourceDefinition _source;
    private readonly Action<Simulation> _arrival;
    private FlowEntity? _held;

    internal SourceState(NetworkRun run, SourceNodeDefinition definition) : base(run, definition, FlowNodeKind.Source)
    {
        _source = definition.Source;
        _arrival = OnArrival;
    }

    internal void Start()
    {
        if (_source.Count > 0) Run.Calendar.Schedule(_source.FirstArrivalTime, _arrival);
    }

    internal override int Content => _held.HasValue ? 1 : 0;
    internal override bool CanReceive => false;
    internal override FlowEntity? Peek() => _held;
    protected override void Store(FlowEntity entity) => _held = entity;
    protected override FlowEntity Remove()
    {
        var entity = _held!.Value;
        _held = null;
        return entity;
    }

    private void OnArrival(Simulation _)
    {
        Accept(Run.CreateEntity(_source.Priority));
        Run.RequestTransfer(this);
        Run.DrainTransfers();
    }

    internal override void AfterTransfer()
    {
        if (ReceivedCount < _source.Count)
            Run.Calendar.Schedule(Run.AfterDelay(_source.ArrivalInterval), _arrival);
    }
}
