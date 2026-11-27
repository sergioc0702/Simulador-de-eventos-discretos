using Simulador.Model;

namespace Simulador.Engine.Flow;

internal sealed class ProcessorState : NodeState
{
    private readonly double _processingTime;
    private readonly Action<Simulation> _completion;
    private FlowEntity? _current;
    private bool _processing;
    private double _startedAt;
    private double _finishedAt;
    private double _busyTime;
    private double _blockedTime;

    internal ProcessorState(NetworkRun run, ProcessorNodeDefinition definition) : base(run, definition, FlowNodeKind.Processor)
    {
        _processingTime = definition.Processor.ProcessingTime;
        _completion = OnCompletion;
    }

    internal override int Content => _current.HasValue ? 1 : 0;
    internal override bool CanReceive => _current is null;
    internal override FlowEntity? Peek() => _processing ? null : _current;

    protected override void Store(FlowEntity entity)
    {
        _current = entity;
        _processing = true;
        _startedAt = Run.Now;
        Run.Calendar.Schedule(Run.AfterDelay(_processingTime), _completion, -1);
    }

    private void OnCompletion(Simulation _)
    {
        _busyTime += Run.Now - _startedAt;
        _finishedAt = Run.Now;
        _processing = false;
        Run.RequestTransfer(this);
        Run.DrainTransfers();
    }

    protected override FlowEntity Remove()
    {
        var entity = _current!.Value;
        _blockedTime += Run.Now - _finishedAt;
        _current = null;
        return entity;
    }

    internal override NodeSnapshot Snapshot()
    {
        var busy = _busyTime + (_processing ? Run.Now - _startedAt : 0);
        var blocked = _blockedTime + (!_processing && _current.HasValue ? Run.Now - _finishedAt : 0);
        return base.Snapshot() with
        {
            CurrentEntityId = _current?.Id,
            IsProcessing = _processing,
            IsBlocked = !_processing && _current.HasValue,
            BusyTime = busy,
            BlockedTime = blocked,
            Utilization = Run.Now == 0 ? 0 : busy / Run.Now
        };
    }
}
