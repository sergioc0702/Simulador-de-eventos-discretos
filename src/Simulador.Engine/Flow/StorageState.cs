using Simulador.Engine.Randomness;
using Simulador.Model;
using Simulador.Engine.Recording;

namespace Simulador.Engine.Flow;

/// <summary>
/// A rack with a slot per part. A part is ready when its minimum stay ends (at once without one);
/// ready parts leave in the order they became ready. Promised places count as taken. Waiting time is
/// the time a part spends here after it was ready.
/// </summary>
internal sealed class StorageState : NodeState
{
    private readonly int _capacity;
    private readonly Distribution? _stay;
    private RandomStream _random;
    private readonly Queue<Stored> _ready = new();
    private int _staying;
    private double _meanStay, _meanWait;

    internal StorageState(NetworkRun run, StorageNodeDefinition definition) : base(run, definition, FlowNodeKind.Storage)
    {
        _capacity = definition.Storage.Capacity;
        _stay = definition.Storage.MinimumStay;
        _random = new RandomStream(StreamSeed.Derive(run.Seed, definition.Id, StreamPurpose.Stay));
    }

    internal override int Content => _staying + _ready.Count;
    internal override bool CanReceive => Content + Reserved < _capacity;
    protected override bool IsFull => Content == _capacity;
    internal override FlowEntity? Peek() => _ready.Count == 0 ? null : _ready.Peek().Entity;

    protected override void Store(FlowEntity entity)
    {
        var entered = Run.Now;
        if (_stay is null)
        {
            Ready(entity, entered, entered);
            return;
        }
        _staying++;
        var readyAt = Run.AfterSampledDelay(_stay, ref _random);
        ScheduleEvent(readyAt, _ =>
        {
            _staying--;
            Ready(entity, entered, readyAt);
            Run.DrainTransfers();
        }, CalendarEventKind.StorageReady);
    }

    private void Ready(FlowEntity entity, double entered, double readyAt)
    {
        _ready.Enqueue(new Stored(entity, entered, readyAt));
        Run.RequestTransfer(this);
    }

    protected override FlowEntity Remove()
    {
        var stored = _ready.Dequeue();
        var now = Run.Now;
        var wait = now - stored.ReadyAt;
        _meanStay += (now - stored.EnteredAt - _meanStay) / (DepartedCount + 1);
        _meanWait += (wait - _meanWait) / (DepartedCount + 1);
        return stored.Entity with { WaitingTime = stored.Entity.WaitingTime + wait };
    }

    internal override NodeSnapshot Snapshot() => base.Snapshot() with
    {
        MeanWaitingTime = _meanWait,
        MeanStayTime = _meanStay,
        ReadyCount = _ready.Count
    };

    private readonly record struct Stored(FlowEntity Entity, double EnteredAt, double ReadyAt);
}
