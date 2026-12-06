using Simulador.Model;
using Simulador.Engine.Recording;

namespace Simulador.Engine.Flow;

/// <summary>What borrows operators: one place of a machine, which the operators walk to.</summary>
internal interface IOperatorClient
{
    /// <summary>The element the operators go to.</summary>
    string Id { get; }
    /// <summary>Set while the operators granted to it walk there.</summary>
    bool OperatorsOnTheWay { set; }
    void OnOperatorsGranted();
}

/// <summary>
/// Interchangeable operators lent to machines. Requests are served in strict arrival order: a
/// request at the head that does not fit holds back the ones behind it, so a machine asking for
/// several operators cannot starve. Content is the number of busy operators.
/// With a walking speed each operator has a place: a granted request takes the free operators nearest
/// to the machine by the way they would walk (lowest number on ties), they walk there (by the aisles
/// if the plant has any) and the machine starts when the last arrives; released operators stay at the
/// machine, or walk home if the group says so, and a call on the way home sets off from where they are.
/// A machine that fails while they come withdraws the request and they are free where they are.
/// </summary>
internal sealed class OperatorPoolState : NodeState
{
    private sealed class Assignment(IOperatorClient machine, int[] operators)
    {
        internal IOperatorClient Machine { get; } = machine;
        internal int[] Operators { get; } = operators;
        internal bool Cancelled { get; set; }
    }

    private readonly int _size;
    private readonly double? _speed;
    private readonly Func<string, PlantPoint> _position;
    private readonly LinkedList<(IOperatorClient Machine, int Count)> _waiting = new();
    private readonly Dictionary<IOperatorClient, Assignment> _assigned = new();
    private readonly bool _returnHome;
    private readonly bool[] _busyOperator;
    private readonly PlantPoint _home;
    private readonly Traveller[] _people; // empty unless they walk
    private double _walkTime;
    private long _walkTrips; // finished walks, operator-seconds
    private int _busy;

    internal OperatorPoolState(NetworkRun run, OperatorPoolNodeDefinition definition, Func<string, PlantPoint> position)
        : base(run, definition, FlowNodeKind.Operators)
    {
        _size = definition.Pool.Count;
        _speed = definition.Pool.WalkSpeed;
        _returnHome = definition.Pool.ReturnHome;
        _position = position;
        _busyOperator = new bool[_size];
        _home = Walks ? position(definition.Id) : default;
        _people = _speed is { } speed ? Enumerable.Range(0, _size).Select(_ => new Traveller(_home, speed)).ToArray() : [];
    }

    internal bool Walks => _speed is not null;
    internal override int Content => _busy;
    internal override bool CanReceive => false;
    internal override FlowEntity? Peek() => null;
    protected override void Store(FlowEntity entity) => throw new InvalidOperationException("Operator groups do not hold entities.");
    protected override FlowEntity Remove() => throw new InvalidOperationException("Operator groups do not hold entities.");

    /// <summary>
    /// Lends the operators now and returns true when they are already at the machine; otherwise the
    /// request waits (or they walk) and the machine hears <see cref="IOperatorClient.OnOperatorsGranted"/>.
    /// </summary>
    internal bool TryAcquire(IOperatorClient machine, int count)
    {
        if (_waiting.Count == 0 && _size - _busy >= count) return Assign(machine, count);
        _waiting.AddLast((machine, count));
        return false;
    }

    /// <summary>The machine is done with its operators; they stay where they are or walk home.</summary>
    internal void Release(IOperatorClient machine)
    {
        var assignment = _assigned[machine];
        _assigned.Remove(machine);
        foreach (var person in assignment.Operators) _busyOperator[person] = false;
        Change(-assignment.Operators.Length);
        Grant();
        if (!_returnHome) return;
        foreach (var person in assignment.Operators)
            if (!_busyOperator[person]) GoHome(person);
    }

    /// <summary>
    /// Withdraws the requests of places that stopped while waiting or while their operators came, all
    /// before granting again, so none of them is granted on the way.
    /// </summary>
    internal void Cancel(IReadOnlyList<IOperatorClient> machines)
    {
        List<int>? freed = null;
        foreach (var machine in machines)
        {
            machine.OperatorsOnTheWay = false;
            if (_assigned.Remove(machine, out var assignment))
            {
                assignment.Cancelled = true;
                foreach (var person in assignment.Operators)
                {
                    if (Walks && _people[person].OnTheWay) StopWalking(person, Run.Now);
                    _busyOperator[person] = false;
                }
                Change(-assignment.Operators.Length);
                (freed ??= []).AddRange(assignment.Operators);
                continue;
            }
            for (var node = _waiting.First; node is not null; node = node.Next)
                if (ReferenceEquals(node.Value.Machine, machine))
                {
                    _waiting.Remove(node);
                    break;
                }
        }
        Grant();
        if (!_returnHome || freed is null) return;
        foreach (var person in freed)
            if (!_busyOperator[person]) GoHome(person);
    }

    private void Grant()
    {
        while (_waiting.First is { } head && _size - _busy >= head.Value.Count)
        {
            _waiting.RemoveFirst();
            if (Assign(head.Value.Machine, head.Value.Count)) head.Value.Machine.OnOperatorsGranted();
        }
    }

    /// <summary>Takes the operators; true when all are already at the machine.</summary>
    private bool Assign(IOperatorClient machine, int count)
    {
        var target = Walks ? _position(machine.Id) : default;
        var now = Run.Now;
        var chosen = Enumerable.Range(0, _size).Where(person => !_busyOperator[person])
            .OrderBy(person => Walks ? Run.TravelLength(_people[person].SpotAt(now), target) : 0).ThenBy(person => person).Take(count).ToArray();
        foreach (var person in chosen) _busyOperator[person] = true;
        Change(count);
        var assignment = new Assignment(machine, chosen);
        _assigned[machine] = assignment;
        if (_speed is not { } speed) return true;

        var last = now;
        foreach (var person in chosen)
        {
            var walker = _people[person];
            if (walker.OnTheWay) StopWalking(person, now); // was going home
            var route = Run.Route(walker.SpotAt(now), target);
            if (route.Length == 0) continue;
            walker.Depart(route, now, Run.AfterDelay(route.Length / speed));
            last = Math.Max(last, walker.ArriveAt);
        }
        if (last == now) return true;
        machine.OperatorsOnTheWay = true;
        ScheduleEvent(last, _ =>
        {
            if (assignment.Cancelled) return;
            foreach (var person in assignment.Operators)
                if (_people[person].OnTheWay) StopWalking(person, last);
            machine.OperatorsOnTheWay = false;
            machine.OnOperatorsGranted();
            Run.DrainTransfers();
        }, CalendarEventKind.OperatorArrival);
        return false;
    }

    /// <summary>A free operator away from home walks back; a call on the way stops the walk.</summary>
    private void GoHome(int person)
    {
        var walker = _people[person];
        var now = Run.Now;
        var route = Run.Route(walker.SpotAt(now), _home);
        if (route.Length == 0) return;
        walker.Depart(route, now, Run.AfterDelay(route.Length / _speed!.Value));
        var trip = walker.Trip;
        ScheduleEvent(walker.ArriveAt, _ =>
        {
            if (walker.Trip == trip) StopWalking(person, walker.ArriveAt);
        }, CalendarEventKind.OperatorReturn);
    }

    /// <summary>Ends the operator's walk at <paramref name="now"/>: there, or where it arrived if earlier.</summary>
    private void StopWalking(int person, double now)
    {
        var walker = _people[person];
        _walkTime += Math.Min(now, walker.ArriveAt) - walker.DepartAt;
        if (now >= walker.ArriveAt) _walkTrips++;
        walker.Stop(now);
    }

    /// <summary>Each operator where it is now; one that arrived early waits at the machine.</summary>
    internal IEnumerable<OperatorMotion> Motion()
    {
        var now = Run.Now;
        for (var person = 0; person < _people.Length; person++)
        {
            var walker = _people[person];
            yield return new OperatorMotion(Id, person, walker.SpotAt(now).Point, walker.OnTheWay && now < walker.ArriveAt);
        }
    }

    private (double Time, long Trips) WalkingAt(double now)
    {
        var time = _walkTime;
        var trips = _walkTrips;
        foreach (var walker in _people)
        {
            if (!walker.OnTheWay) continue;
            time += Math.Min(now, walker.ArriveAt) - walker.DepartAt;
            if (now >= walker.ArriveAt) trips++;
        }
        return (time, trips);
    }

    private void Change(int delta)
    {
        _busy += delta;
        ObserveContent();
    }

    internal override NodeSnapshot Snapshot()
    {
        var snapshot = base.Snapshot();
        var now = Run.Now;
        var (walked, trips) = Walks ? WalkingAt(now) : default;
        return snapshot with
        {
            // Busy operator-seconds per operator, so utilization = busy time / observed time as in machines.
            BusyTime = snapshot.MeanContent * now / _size,
            Utilization = snapshot.MeanContent / _size,
            WaitingRequests = _waiting.Count,
            WalkTime = walked,
            Trips = trips,
            Distance = walked * (_speed ?? 0)
        };
    }
}
