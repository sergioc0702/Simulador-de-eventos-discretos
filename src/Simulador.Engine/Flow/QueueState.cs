using Simulador.Model;

namespace Simulador.Engine.Flow;

internal sealed class QueueState : NodeState
{
    private readonly int? _capacity;
    private readonly Queue<WaitingEntity>? _fifo;
    private readonly PriorityQueue<WaitingEntity, (int Priority, long Sequence)>? _priority;
    private long _sequence;

    internal QueueState(NetworkRun run, QueueNodeDefinition definition) : base(run, definition, FlowNodeKind.Queue)
    {
        _capacity = definition.Queue.Capacity;
        if (definition.Queue.Discipline == QueueDiscipline.Fifo) _fifo = new();
        else _priority = new();
    }

    internal override int Content => _fifo?.Count ?? _priority!.Count;
    internal override bool CanReceive => _capacity is null || Content < _capacity;
    internal override FlowEntity? Peek() => Content == 0 ? null : (_fifo?.Peek() ?? _priority!.Peek()).Entity;

    protected override void Store(FlowEntity entity)
    {
        var entry = new WaitingEntity(entity, Run.Now);
        if (_fifo is not null) _fifo.Enqueue(entry);
        else _priority!.Enqueue(entry, (entity.Priority, _sequence++));
        Run.RequestTransfer(this);
    }

    protected override FlowEntity Remove()
    {
        var entry = _fifo?.Dequeue() ?? _priority!.Dequeue();
        return entry.Entity with { WaitingTime = entry.Entity.WaitingTime + (Run.Now - entry.EnteredAt) };
    }

    private readonly record struct WaitingEntity(FlowEntity Entity, double EnteredAt);
}
