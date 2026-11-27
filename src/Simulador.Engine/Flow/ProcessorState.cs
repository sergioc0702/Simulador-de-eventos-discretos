using Simulador.Model;
using Simulador.Engine.Statistics;

namespace Simulador.Engine.Flow;

internal sealed class ProcessorState : NodeState
{
    private readonly double _processingTime;
    private readonly Action<Simulation> _completion;
    private FlowEntity? _current;
    private bool _processing;
    private double _startedAt;
    private double _busyTime;
    private StateDuration _idle = new(initiallyActive: true);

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
        _idle.Set(Run.Now, false);
        Run.Calendar.Schedule(Run.AfterDelay(_processingTime), _completion, -1);
    }

    private void OnCompletion(Simulation _)
    {
        _busyTime += Run.Now - _startedAt;
        _processing = false;
        IsBlocked = true;
        Run.RequestTransfer(this);
        Run.DrainTransfers();
    }

    protected override FlowEntity Remove()
    {
        var entity = _current!.Value;
        _current = null;
        _idle.Set(Run.Now, true);
        return entity;
    }

    internal override NodeSnapshot Snapshot()
    {
        var busy = _busyTime + (_processing ? Run.Now - _startedAt : 0);
        return base.Snapshot() with
        {
            CurrentEntityId = _current?.Id,
            IsProcessing = _processing,
            IsBlocked = !_processing && _current.HasValue,
            BusyTime = busy,
            IdleTime = _idle.TimeAt(Run.Now),
            Utilization = Run.Now == 0 ? 0 : busy / Run.Now
        };
    }
}
