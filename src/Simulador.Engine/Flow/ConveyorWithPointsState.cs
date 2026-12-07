using Simulador.Engine.Recording;
using Simulador.Model;

namespace Simulador.Engine.Flow;

/// <summary>Piecewise constant velocities between checkpoints, contact, entry clearance and release.</summary>
internal sealed class ConveyorWithPointsState : NodeState
{
    private sealed class Carried(FlowEntity entity)
    {
        internal FlowEntity Entity { get; } = entity;
        internal double Position;
        internal double HeldUntil;
        internal int NextPoint;
        internal bool Moving;
    }

    private readonly ConveyorDefinition _belt;
    private readonly ConveyorCheckpoint[] _points;
    private readonly List<Carried> _parts = [];
    private readonly SortedSet<double> _wakeTimes = [];
    private readonly Action<Simulation> _wake;
    private readonly double _tolerance;
    private double _updatedAt;

    internal ConveyorWithPointsState(NetworkRun run, ConveyorNodeDefinition definition)
        : base(run, definition, FlowNodeKind.Conveyor)
    {
        _belt = definition.Conveyor;
        _points = _belt.Checkpoints.OrderBy(point => point.Position).ToArray();
        _tolerance = Math.Min(_belt.Spacing * 1e-8, _belt.Length * 1e-11);
        _wake = Wake;
    }

    internal override int Content => _parts.Count;
    protected override bool IsFull => Content >= _belt.Capacity;
    internal override bool CanReceive => Content + Reserved < _belt.Capacity &&
        (Content == 0 || PositionAt(_parts[^1], Run.Now) >= _belt.Spacing - _tolerance);
    internal override FlowEntity? Peek()
    {
        if (Content == 0) return null;
        var front = _parts[0];
        return front.NextPoint == _points.Length && front.HeldUntil <= Run.Now && front.Position >= _belt.Length - _tolerance
            ? front.Entity : null;
    }

    protected override void Store(FlowEntity entity)
    {
        AdvancePositions();
        _parts.Add(new(entity));
        PlanMotion();
    }

    protected override FlowEntity Remove()
    {
        AdvancePositions();
        var entity = _parts[0].Entity;
        _parts.RemoveAt(0);
        PlanMotion();
        return entity;
    }

    internal BeltMotion Motion()
    {
        var positions = new double[Content];
        var types = new int[Content];
        for (var i = 0; i < Content; i++)
        {
            var part = _parts[i];
            positions[i] = PositionAt(part, Run.Now);
            types[i] = part.Entity.Type;
        }
        return new(Id, Array.AsReadOnly(positions)) { Types = Array.AsReadOnly(types) };
    }

    private double StopOf(Carried part) => part.NextPoint < _points.Length ? _points[part.NextPoint].Position : _belt.Length;

    private double PositionAt(Carried part, double time) =>
        part.Moving ? Math.Min(StopOf(part), part.Position + (time - _updatedAt) * _belt.Speed) : part.Position;

    private void AdvancePositions()
    {
        Carried? ahead = null;
        foreach (var part in _parts)
        {
            var position = PositionAt(part, Run.Now);
            if (ahead is not null) position = Math.Min(position, ahead.Position - _belt.Spacing);
            part.Position = Math.Max(part.Position, position);
            ahead = part;
        }
        _updatedAt = Run.Now;
    }

    private void Wake(Simulation calendar)
    {
        _wakeTimes.Remove(Run.Now);
        AdvancePositions();
        List<string>? observations = null;
        foreach (var part in _parts)
        {
            if (part.HeldUntil > Run.Now) continue;
            // A point is consumed before planning the next movement, even if another piece still blocks it.
            if (part.NextPoint >= _points.Length || part.Position < StopOf(part) - _tolerance) continue;
            var point = _points[part.NextPoint++];
            if (point.Dwell > 0) part.HeldUntil = Run.AfterDelay(point.Dwell);
            if (calendar.InspectsEvents)
            {
                observations ??= [];
                observations.Add($"{(point.Dwell > 0 ? "Estación" : "Sensor")} «{point.Name}» · pieza {part.Entity.Id}");
            }
        }
        if (observations is not null) calendar.DescribeCurrentEvent(string.Join(" / ", observations));
        PlanMotion();
        if (Peek().HasValue) Run.RequestTransfer(this);
        if (CanReceive) NotifyUpstream();
        Run.DrainTransfers();
    }

    private void PlanMotion()
    {
        var until = double.PositiveInfinity;
        Carried? ahead = null;
        foreach (var part in _parts)
        {
            var remaining = StopOf(part) - part.Position;
            var gap = ahead is null ? double.PositiveInfinity : ahead.Position - part.Position - _belt.Spacing;
            part.Moving = part.HeldUntil <= Run.Now && remaining > _tolerance &&
                (gap > _tolerance || ahead is { Moving: true });
            if (part.HeldUntil > Run.Now)
                until = Math.Min(until, part.HeldUntil - Run.Now);
            else if (remaining <= _tolerance && part.NextPoint < _points.Length)
                until = 0;
            else if (part.Moving)
            {
                until = Math.Min(until, remaining / _belt.Speed);
                if (ahead is { Moving: false }) until = Math.Min(until, gap / _belt.Speed);
            }
            ahead = part;
        }
        if (ahead is { Moving: true } tail && tail.Position < _belt.Spacing - _tolerance && Content < _belt.Capacity)
            until = Math.Min(until, (_belt.Spacing - tail.Position) / _belt.Speed);
        var when = Run.Now + until;
        if (!double.IsFinite(when)) return;
        if (until > 0 && when == Run.Now) when = Math.BitIncrement(when);
        // A previously scheduled earlier wake can safely recalculate after a change of occupancy.
        if (_wakeTimes.Count > 0 && _wakeTimes.Min <= when) return;
        _wakeTimes.Add(when);
        ScheduleEvent(when, _wake, CalendarEventKind.BeltMotion);
    }
}
