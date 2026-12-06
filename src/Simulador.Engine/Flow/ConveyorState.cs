using Simulador.Model;
using Simulador.Engine.Recording;

namespace Simulador.Engine.Flow;

/// <summary>
/// Accumulating conveyor. Every entity moves at the belt speed or stands still, never closer than the
/// spacing to the one ahead, so its position is min(v·(t − entry), position ahead − s); the front also
/// stops at the end and, after a departure at d, is at most L − s + v·(t − d). Both the arrival of the
/// front at the end and the next moment the start has room follow in closed form from that.
/// </summary>
internal sealed class ConveyorState : NodeState
{
    private readonly double _length, _speed, _spacing;
    private readonly int _capacity;
    private readonly Queue<Carried> _belt = new();
    private readonly Action<Simulation> _frontArrives;
    private readonly Action<Simulation> _roomAtStart;
    private double _lastEntry = double.NegativeInfinity;
    private double _lastDeparture = double.NegativeInfinity;
    private double _frontReady;

    internal ConveyorState(NetworkRun run, ConveyorNodeDefinition definition) : base(run, definition, FlowNodeKind.Conveyor)
    {
        _length = definition.Conveyor.Length;
        _speed = definition.Conveyor.Speed;
        _spacing = definition.Conveyor.Spacing;
        _capacity = definition.Conveyor.Capacity;
        _frontArrives = _ =>
        {
            if (Peek().HasValue) Run.RequestTransfer(this);
            Run.DrainTransfers();
        };
        _roomAtStart = _ =>
        {
            if (CanReceive) NotifyUpstream();
            Run.DrainTransfers();
        };
    }

    internal override int Content => _belt.Count;
    internal override bool CanReceive => _belt.Count + Reserved < _capacity && Run.Now >= NextEntryTime();
    protected override bool IsFull => _belt.Count >= _capacity;
    internal override FlowEntity? Peek() => _belt.Count > 0 && Run.Now >= _frontReady ? _belt.Peek().Entity : null;

    protected override void Store(FlowEntity entity)
    {
        _belt.Enqueue(new Carried(entity, Run.Now));
        _lastEntry = Run.Now;
        if (_belt.Count == 1) ScheduleFront();
        ScheduleRoom();
    }

    protected override FlowEntity Remove()
    {
        var carried = _belt.Dequeue();
        _lastDeparture = Run.Now;
        if (_belt.Count > 0) ScheduleFront();
        ScheduleRoom();
        return carried.Entity;
    }

    /// <summary>Where each entity is now, front first, and its type: the closed-form positions of the class summary.</summary>
    internal BeltMotion Motion()
    {
        var now = Run.Now;
        var positions = new double[_belt.Count];
        var types = new int[_belt.Count];
        var i = 0;
        foreach (var carried in _belt)
        {
            types[i] = carried.Entity.Type;
            var position = Math.Min(_speed * (now - carried.EnteredAt), _length);
            position = i == 0
                ? Math.Min(position, _length - _spacing + _speed * (now - _lastDeparture))
                : Math.Min(position, positions[i - 1] - _spacing);
            positions[i++] = Math.Max(position, 0);
        }
        return new BeltMotion(Id, Array.AsReadOnly(positions)) { Types = Array.AsReadOnly(types) };
    }

    /// <summary>When the last entity will be one spacing from the start, or never before the next departure.</summary>
    private double NextEntryTime()
    {
        var count = _belt.Count;
        if (count == 0) return double.NegativeInfinity;
        if (count >= _capacity) return double.PositiveInfinity;
        return Math.Max(_lastEntry + _spacing / _speed, _lastDeparture + ((count + 1) * _spacing - _length) / _speed);
    }

    private void ScheduleFront()
    {
        _frontReady = Math.Max(_belt.Peek().EnteredAt + _length / _speed, _lastDeparture + _spacing / _speed);
        ScheduleEvent(_frontReady, _frontArrives, CalendarEventKind.BeltReady);
    }

    private void ScheduleRoom()
    {
        var time = NextEntryTime();
        if (time > Run.Now && double.IsFinite(time)) ScheduleEvent(time, _roomAtStart, CalendarEventKind.BeltRoom);
    }

    private readonly record struct Carried(FlowEntity Entity, double EnteredAt);
}
