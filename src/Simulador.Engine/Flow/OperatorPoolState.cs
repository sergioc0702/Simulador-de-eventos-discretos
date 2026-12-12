using Simulador.Model;
using Simulador.Engine.Recording;

namespace Simulador.Engine.Flow;

/// <summary>What borrows operators: one place of a machine, which the operators walk to.</summary>
internal interface IOperatorClient
{
    /// <summary>The element the operators go to.</summary>
    string Id { get; }
    int StagePriority => 0;
    /// <summary>Set while the operators granted to it walk there.</summary>
    bool OperatorsOnTheWay { get; set; }
    string TaskName { get; }
    void OnOperatorsGranted();
}

/// <summary>
/// Interchangeable operators lent to machines or dispatched for transfers. By default requests are FIFO: a
/// request at the head that does not fit holds back the ones behind it, so a machine asking for
/// several operators cannot starve. Content is the number of busy operators.
/// With a walking speed each operator has a place: a granted request takes the free operators nearest
/// to the machine by the way they would walk (lowest number on ties), they walk there (by the aisles
/// if the plant has any) and the machine starts when the last arrives; released operators stay at the
/// machine, or walk home if the group says so, and a call on the way home sets off from where they are.
/// A machine that fails while they come withdraws the request and they are free where they are.
/// </summary>
internal sealed partial class OperatorPoolState : NodeState, IEntityTransport
{
    private readonly record struct Request(IOperatorClient Client, int Count, long Order, double Since)
    {
        internal int Priority { get; } = Client is OperatorTransfer transfer ? transfer.Priority : Client.StagePriority;
    }

    private sealed class Assignment(Request request, int[] operators)
    {
        internal Request Request { get; } = request;
        internal int[] Operators { get; } = operators;
        internal bool Cancelled { get; set; }
    }

    private readonly int _size;
    private readonly double? _speed;
    private readonly Func<string, PlantPoint> _position;
    private readonly LinkedList<Request> _waiting = new();
    private readonly OperatorDispatchMode _dispatch;
    private long _requestOrder;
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
        _dispatch = definition.Pool.Dispatch;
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
        var request = new Request(machine, count, _requestOrder++, Run.Now);
        if (_waiting.Count == 0 && _size - _busy >= count) return Assign(request);
        var queued = Enqueue(request);
        if (queued == _waiting.First && _size - _busy >= count)
        {
            _waiting.RemoveFirst();
            return Assign(request);
        }
        var canRedirect = _dispatch == OperatorDispatchMode.PreemptiveTasks ||
            (_dispatch == OperatorDispatchMode.PreemptivePriority && machine is OperatorTransfer);
        if (canRedirect && queued == _waiting.First && count == 1 && TryPreempt(request))
        {
            _waiting.Remove(queued);
            return Assign(request);
        }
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
                if (ReferenceEquals(node.Value.Client, machine))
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

    private LinkedListNode<Request> Enqueue(Request request)
    {
        if (_dispatch != OperatorDispatchMode.Fifo)
        {
            for (var next = _waiting.First; next is not null; next = next.Next)
            {
                var earlier = request.Priority < next.Value.Priority ||
                    (request.Priority == next.Value.Priority && request.Order < next.Value.Order);
                if (!earlier) continue;
                return _waiting.AddBefore(next, request);
            }
        }
        return _waiting.AddLast(request);
    }

    private bool TryPreempt(Request urgent)
    {
        if (_busy != _size) return false;
        var victim = _assigned.Values
            .Where(assignment => assignment.Operators.Length == 1 && assignment.Request.Client.OperatorsOnTheWay
                && (_dispatch == OperatorDispatchMode.PreemptiveTasks || assignment.Request.Client is OperatorTransfer)
                && assignment.Request.Priority > urgent.Priority && !_people[assignment.Operators[0]].IsProtectedAt(Run.Now))
            .OrderByDescending(assignment => assignment.Request.Priority).ThenByDescending(assignment => assignment.Request.Order)
            .FirstOrDefault();
        if (victim is null) return false;

        var request = victim.Request;
        var person = victim.Operators[0];
        victim.Cancelled = true;
        request.Client.OperatorsOnTheWay = false;
        _assigned.Remove(request.Client);
        StopWalking(person, Run.Now);
        _busyOperator[person] = false;
        Change(-1);
        Enqueue(request);
        return true;
    }

    private void Grant()
    {
        while (_waiting.First is { } head && _size - _busy >= head.Value.Count)
        {
            _waiting.RemoveFirst();
            if (Assign(head.Value)) head.Value.Client.OnOperatorsGranted();
        }
    }

    /// <summary>Takes the operators; true when all are already at the machine.</summary>
    private bool Assign(Request request)
    {
        var (machine, count, _, _) = request;
        var target = Walks ? _position(machine.Id) : default;
        var now = Run.Now;
        var chosen = Enumerable.Range(0, _size).Where(person => !_busyOperator[person])
            .OrderBy(person => Walks ? Run.TravelLength(_people[person], target) : 0).ThenBy(person => person).Take(count).ToArray();
        foreach (var person in chosen) _busyOperator[person] = true;
        Change(count);
        var assignment = new Assignment(request, chosen);
        _assigned[machine] = assignment;
        if (!Walks) return true;

        var last = now;
        foreach (var person in chosen)
        {
            var walker = _people[person];
            if (walker.OnTheWay) StopWalking(person, now); // was going home
            Run.StartTravel(walker, target, startIfStationary: false);
            if (!walker.OnTheWay) continue;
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
        var previous = walker.Trip;
        Run.StartTravel(walker, _home, startIfStationary: false);
        var trip = walker.Trip;
        if (trip == previous) return;
        ScheduleEvent(walker.ArriveAt, _ =>
        {
            if (walker.Trip == trip) StopWalking(person, walker.ArriveAt);
        }, CalendarEventKind.OperatorReturn);
    }

    /// <summary>Ends the operator's walk at <paramref name="now"/>: there, or where it arrived if earlier.</summary>
    private void StopWalking(int person, double now)
    {
        var walker = _people[person];
        if (walker.IsProtectedAt(now)) return;
        _walkTime += walker.MovingTimeAt(now);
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
            yield return new OperatorMotion(Id, person, walker.SpotAt(now).Point, walker.OnTheWay && now < walker.ArriveAt && !walker.IsWaitingForTraffic(now));
        }
    }

    private (double Time, long Trips) WalkingAt(double now)
    {
        var time = _walkTime;
        var trips = _walkTrips;
        foreach (var walker in _people)
        {
            if (!walker.OnTheWay) continue;
            time += walker.MovingTimeAt(now);
            if (now >= walker.ArriveAt) trips++;
        }
        return (time, trips);
    }

    private void Change(int delta)
    {
        _busy += delta;
        ObserveContent();
    }

    internal PoolReport Inspect()
    {
        var tasks = new List<PoolTask>();
        foreach (var assignment in _assigned.Values.OrderBy(a => a.Operators[0]))
        {
            var r = assignment.Request;
            var people = string.Join(", ", assignment.Operators.Select(p => $"#{p + 1}"));
            tasks.Add(new(r.Client.Id, r.Client.TaskName, r.Count, r.Priority, r.Since,
                (r.Client.OperatorsOnTheWay ? "En camino " : "Asignado ") + people));
        }
        foreach (var r in _waiting)
            tasks.Add(new(r.Client.Id, r.Client.TaskName, r.Count, r.Priority, r.Since, "En espera"));
        return new(Id, _size, _busy, _waiting.Count, tasks.AsReadOnly());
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
