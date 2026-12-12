using Simulador.Model;
using Simulador.Engine.Recording;

namespace Simulador.Engine.Flow;

/// <summary>One entity on its way from <see cref="Origin"/> to <see cref="Target"/>, where its place is reserved.</summary>
internal sealed class TransportTrip(TransporterPoolState pool, NodeState origin, NodeState target, FlowEntity entity) : IEntityTransfer
{
    void IEntityTransfer.TryLoad() => pool.TryLoad(this);
    internal NodeState Origin { get; } = origin;
    internal NodeState Target { get; } = target;
    internal FlowEntity Entity { get; set; } = entity;
    internal int Vehicle { get; set; } = -1;
    internal bool WaitingAtOrigin { get; set; }
}

/// <summary>
/// Vehicles that carry up to the group's capacity of entities. Requests are served in arrival order; a
/// new request goes to the nearest free vehicle by the way it would travel (lowest number on ties),
/// unless a vehicle with room is loading at the same origin: then it joins that vehicle. A vehicle
/// travels empty to the origin and loads; while there it also loads the origin's next entities as they
/// ask, up to its capacity, without waiting for more. It then stops at each destination in the order
/// its first entity was loaded, delivering each entity as soon as the destination can take it, and
/// stays where it unloaded last, or goes home if the group says so; a request on the way home sets off
/// from where the vehicle is. Content is the number of busy vehicles.
/// </summary>
internal sealed partial class TransporterPoolState : NodeState, IEntityTransport
{
    private enum Activity { Idle, EmptyTravel, LoadedTravel, Handling, Waiting, Returning, ChargeQueue, Charging }

    private readonly TransporterPoolDefinition _fleet;
    private readonly Func<string, PlantPoint> _position;
    private readonly PlantPoint _home;
    private readonly Traveller[] _vehicles;
    private readonly List<TransportTrip>[] _cargo; // on board, in loading order
    private readonly NodeState?[] _loadingAt;      // the origin a vehicle is loading at
    private readonly TransportTrip?[] _joined;     // that origin's next entity, loaded after the current one
    private readonly NodeState?[] _stop;           // the destination a vehicle is unloading at
    private readonly Activity[] _activity;
    private readonly double[] _since;
    private readonly double[] _activityTime = new double[(int)Activity.Charging + 1];
    private readonly AgvOperations? _agv;
    private readonly LinkedList<TransportTrip> _requests = new();
    private readonly List<TransportTrip> _deliveries = new();
    private int _busy;
    private long _trips, _carried;
    private double _distance;

    internal TransporterPoolState(NetworkRun run, TransporterPoolNodeDefinition definition, Func<string, PlantPoint> position)
        : base(run, definition, FlowNodeKind.Transporters)
    {
        _fleet = definition.Fleet;
        _position = position;
        _home = position(definition.Id);
        _vehicles = Enumerable.Range(0, _fleet.Count).Select(_ => new Traveller(_home, _fleet.Speed)).ToArray();
        _cargo = Enumerable.Range(0, _fleet.Count).Select(_ => new List<TransportTrip>()).ToArray();
        _loadingAt = new NodeState?[_fleet.Count];
        _joined = new TransportTrip?[_fleet.Count];
        _stop = new NodeState?[_fleet.Count];
        _activity = new Activity[_fleet.Count];
        _since = new double[_fleet.Count];
        if (_fleet.Battery is { } battery) _agv = new(this, battery);
    }

    internal override int Content => _busy;
    internal override bool CanReceive => false;
    internal override FlowEntity? Peek() => null;
    internal bool HasWaitingDeliveries => _deliveries.Count > 0;
    protected override void Store(FlowEntity entity) => throw new InvalidOperationException("Transporter groups do not hold entities.");
    protected override FlowEntity Remove() => throw new InvalidOperationException("Transporter groups do not hold entities.");

    /// <summary>The target's place is already reserved; the entity stays at the origin until loaded.</summary>
    void IEntityTransport.Request(NodeState origin, NodeState target, FlowEntity entity)
    {
        var trip = new TransportTrip(this, origin, target, entity);
        origin.PendingTrip = trip;
        if (_agv is { } agv)
        {
            agv.Request(trip);
            return;
        }
        for (var i = 0; i < _vehicles.Length; i++)
            if (ReferenceEquals(_loadingAt[i], origin) && _joined[i] is null && _cargo[i].Count < _fleet.Capacity)
            {
                // The vehicle is already there: it takes this entity after the one it is loading.
                trip.Vehicle = i;
                _joined[i] = trip;
                return;
            }
        Assign(trip);
    }

    /// <summary>Gives the trip to the nearest free vehicle, or queues it behind earlier requests.</summary>
    private void Assign(TransportTrip trip)
    {
        if (_requests.Count > 0)
        {
            _requests.AddLast(trip);
            return;
        }
        var from = _position(trip.Origin.Id);
        var hasFreeVehicle = false;
        var (chosen, nearest) = (-1, double.PositiveInfinity);
        for (var i = 0; i < _vehicles.Length; i++)
        {
            if (_activity[i] is not (Activity.Idle or Activity.Returning)) continue;
            hasFreeVehicle = true;
            var length = Run.TravelLength(_vehicles[i], from);
            if (length < nearest) (chosen, nearest) = (i, length);
        }
        if (chosen < 0 && hasFreeVehicle && _busy == 0)
            throw new InvalidOperationException($"Ningún vehículo de «{Id}» puede llegar a «{trip.Origin.Id}». Revisa el sentido de los pasillos.");
        if (chosen < 0) _requests.AddLast(trip);
        else Dispatch(chosen, trip);
    }

    private void Dispatch(int vehicle, TransportTrip trip)
    {
        trip.Vehicle = vehicle;
        _busy++;
        ObserveContent();
        Travel(vehicle, _position(trip.Origin.Id), Activity.EmptyTravel, () => ArriveAtOrigin(trip));
    }

    private void Travel(int vehicle, PlantPoint destination, Activity activity, Action arrive)
    {
        var traveller = _vehicles[vehicle];
        var now = Run.Now;
        _distance -= traveller.Stop(now); // only the way home is ever cut short
        var length = Run.StartTravel(traveller, destination);
        _distance += length;
        _agv?.TravelStarted(vehicle, length);
        Become(vehicle, activity);
        var trip = traveller.Trip;
        ScheduleEvent(traveller.ArriveAt, _ =>
        {
            if (traveller.Trip != trip) return;
            traveller.Arrive();
            _agv?.TravelFinished(vehicle);
            arrive();
            Run.DrainTransfers();
        }, CalendarEventKind.VehicleArrival);
    }

    private void ArriveAtOrigin(TransportTrip trip)
    {
        Become(trip.Vehicle, Activity.Waiting);
        trip.WaitingAtOrigin = true;
        TryLoad(trip);
    }

    /// <summary>Loads when the reserved entity can leave the origin (a machine in repair keeps it).</summary>
    internal void TryLoad(TransportTrip trip)
    {
        if (!trip.WaitingAtOrigin || !trip.Origin.CanRelease(trip.Entity)) return;
        trip.WaitingAtOrigin = false;
        var vehicle = trip.Vehicle;
        var entity = trip.Origin.TakeReserved(trip.Entity);
        Run.Recording?.Leave(entity.Id);
        trip.Entity = trip.Origin.Triggers is { } triggers ? triggers.Complete(entity) : entity;
        Run.Recording?.Enter(trip.Entity, Id);
        trip.Origin.PendingTrip = null;
        _cargo[vehicle].Add(trip);
        _loadingAt[vehicle] = trip.Origin;
        trip.Origin.AfterTransfer();
        Become(vehicle, Activity.Handling);
        ScheduleEvent(Run.AfterDelay(_fleet.LoadTime), _ =>
        {
            Loaded(vehicle);
            Run.DrainTransfers();
        }, CalendarEventKind.VehicleLoaded);
    }

    /// <summary>Loading ended: load the entity that joined, or set off for the first stop.</summary>
    private void Loaded(int vehicle)
    {
        var origin = _loadingAt[vehicle]!;
        if (_joined[vehicle] is { } next)
        {
            _joined[vehicle] = null;
            if (origin.CanRelease(next.Entity))
            {
                next.WaitingAtOrigin = true;
                TryLoad(next);
                return;
            }
            // It cannot leave now (a machine in repair keeps it): it waits for a vehicle like any other.
            next.Vehicle = -1;
            Assign(next);
        }
        _loadingAt[vehicle] = null;
        NextStop(vehicle);
    }

    /// <summary>Travels to the destination of the earliest entity on board, or frees the empty vehicle.</summary>
    private void NextStop(int vehicle)
    {
        if (_cargo[vehicle].Count == 0)
        {
            Free(vehicle);
            return;
        }
        var target = _cargo[vehicle][0].Target;
        Travel(vehicle, _position(target.Id), Activity.LoadedTravel, () =>
        {
            _stop[vehicle] = target;
            Unload(vehicle);
        });
    }

    /// <summary>At a stop: hands over the next entity for it, or moves on when none is left.</summary>
    private void Unload(int vehicle)
    {
        var stop = _stop[vehicle]!;
        var trip = _cargo[vehicle].Find(trip => ReferenceEquals(trip.Target, stop));
        if (trip is null)
        {
            _stop[vehicle] = null;
            NextStop(vehicle);
            return;
        }
        if (TryDeliver(trip)) return;
        Become(vehicle, Activity.Waiting);
        _deliveries.Add(trip);
    }

    private bool TryDeliver(TransportTrip trip)
    {
        trip.Target.Unreserve(trip.Entity, trip.Origin.Id);
        if (!trip.Target.Accepts(trip.Entity, hasReservation: true, origin: trip.Origin.Id))
        {
            trip.Target.Reserve(trip.Entity, trip.Origin.Id);
            return false;
        }
        Run.Recording?.Leave(trip.Entity.Id);
        trip.Target.Accept(trip.Entity, trip.Origin);
        var vehicle = trip.Vehicle;
        _cargo[vehicle].Remove(trip);
        _carried++;
        if (_cargo[vehicle].Count == 0) _trips++;
        Become(vehicle, Activity.Handling);
        ScheduleEvent(Run.AfterDelay(_fleet.UnloadTime), _ => { Unload(vehicle); Run.DrainTransfers(); }, CalendarEventKind.VehicleUnloaded);
        return true;
    }

    /// <summary>Space may have opened at a target: try the waiting deliveries in arrival order.</summary>
    internal void RetryDeliveries()
    {
        for (var i = 0; i < _deliveries.Count;)
            if (TryDeliver(_deliveries[i])) _deliveries.RemoveAt(i);
            else i++;
    }

    private void Free(int vehicle)
    {
        if (_agv is { } agv)
        {
            _busy--;
            ObserveContent();
            if (_vehicles[vehicle].SpotAt(Run.Now).Point == _home) agv.ReturnedToBase(vehicle);
            else Travel(vehicle, _home, Activity.Returning, () => agv.ReturnedToBase(vehicle));
            return;
        }
        if (_requests.First is { } next)
        {
            _requests.RemoveFirst();
            _busy--;
            Dispatch(vehicle, next.Value);
            return;
        }
        Become(vehicle, Activity.Idle);
        _busy--;
        ObserveContent();
        if (_fleet.ReturnHome && _vehicles[vehicle].SpotAt(Run.Now).Point != _home)
            Travel(vehicle, _home, Activity.Returning, () => Become(vehicle, Activity.Idle));
    }

    /// <summary>Each vehicle where it is now: on its way, or at rest.</summary>
    internal IEnumerable<VehicleMotion> Motion()
    {
        var now = Run.Now;
        for (var i = 0; i < _vehicles.Length; i++)
        {
            var moving = _activity[i] is Activity.EmptyTravel or Activity.LoadedTravel or Activity.Returning;
            yield return new VehicleMotion(Id, i, _vehicles[i].SpotAt(now).Point, _cargo[i].Count,
                moving && !_vehicles[i].IsWaitingForTraffic(now));
        }
    }

    /// <summary>The types on board each loaded vehicle.</summary>
    internal IEnumerable<CargoMotion> Cargo()
    {
        for (var i = 0; i < _vehicles.Length; i++)
            if (_cargo[i].Count > 0) yield return new CargoMotion(Id, i, _cargo[i].Select(trip => trip.Entity.Type).ToArray());
    }

    private void Become(int vehicle, Activity activity)
    {
        var now = Run.Now;
        _activityTime[(int)_activity[vehicle]] += now - _since[vehicle];
        _activity[vehicle] = activity;
        _since[vehicle] = now;
    }

    private double TimeIn(Activity activity)
    {
        var total = _activityTime[(int)activity];
        for (var i = 0; i < _activity.Length; i++)
            if (_activity[i] == activity) total += Run.Now - _since[i];
        return total;
    }

    internal override NodeSnapshot Snapshot()
    {
        var now = Run.Now;
        var busy = TimeIn(Activity.EmptyTravel) + TimeIn(Activity.LoadedTravel) + TimeIn(Activity.Handling) + TimeIn(Activity.Waiting);
        var distance = _distance - _vehicles.Sum(vehicle => vehicle.DistanceRemainingAt(now));
        return base.Snapshot() with
        {
            // Busy vehicle-seconds per vehicle, so utilization = busy time / observed time as in machines.
            BusyTime = busy / _fleet.Count,
            IdleTime = TimeIn(Activity.Idle),
            Utilization = now == 0 ? 0 : busy / (now * _fleet.Count),
            WaitingRequests = _requests.Count,
            Trips = _trips,
            CarriedCount = _carried,
            Distance = Math.Max(0, distance),
            EmptyTravelTime = TimeIn(Activity.EmptyTravel),
            LoadedTravelTime = TimeIn(Activity.LoadedTravel),
            HandlingTime = TimeIn(Activity.Handling),
            VehicleWaitTime = TimeIn(Activity.Waiting),
            ReturnTime = TimeIn(Activity.Returning),
            BatteryPercent = _agv?.MeanPercent(now),
            ChargingVehicles = _agv?.Charging ?? 0,
            WaitingForCharger = _agv?.Waiting ?? 0
        };
    }
}
