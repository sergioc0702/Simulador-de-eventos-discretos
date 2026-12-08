using Simulador.Engine.Recording;
using Simulador.Model;

namespace Simulador.Engine.Flow;

internal sealed partial class TransporterPoolState
{
    private sealed class AgvOperations
    {
        private readonly TransporterPoolState _pool;
        private readonly AgvBatteryDefinition _settings;
        private readonly Battery[] _vehicles;
        private readonly Queue<int> _chargeQueue = new();
        private readonly Dictionary<(string Origin, string Target), double> _required = new();

        internal AgvOperations(TransporterPoolState pool, AgvBatteryDefinition settings)
        {
            _pool = pool;
            _settings = settings;
            _vehicles = Enumerable.Range(0, pool._fleet.Count).Select(_ => new Battery(settings.RangeMetres)).ToArray();
        }

        internal int Charging { get; private set; }
        internal int Waiting => _chargeQueue.Count;

        internal void Request(TransportTrip trip)
        {
            var key = (trip.Origin.Id, trip.Target.Id);
            if (!_required.TryGetValue(key, out var required))
            {
                var pickup = _pool._position(trip.Origin.Id);
                var delivery = _pool._position(trip.Target.Id);
                var home = _pool._home;
                required = Leg(home, pickup) + Leg(pickup, delivery) + Leg(delivery, home) + _settings.ReserveMetres;
                if (!Fits(_settings.RangeMetres, required))
                    throw new InvalidOperationException($"El AGV «{_pool.Id}» necesita {required:0.##} m de autonomía para «{trip.Origin.Id}» → «{trip.Target.Id}», incluido el regreso y la reserva. Aumenta su autonomía o acorta el recorrido.");
                _required.Add(key, required);
            }
            _pool._requests.AddLast(trip);
            DispatchRequests();

            double Leg(PlantPoint from, PlantPoint to) => _pool.Run.Route(new PlantSpot(from), to).Length;
        }

        internal void ReturnedToBase(int vehicle)
        {
            _pool.Become(vehicle, Activity.Idle);
            DispatchRequests();
        }

        private void DispatchRequests()
        {
            while (_pool._requests.First is { } head)
            {
                var trip = head.Value;
                var required = _required[(trip.Origin.Id, trip.Target.Id)];
                var vehicle = FindIdle(required);
                if (vehicle < 0)
                {
                    QueueCharges();
                    return;
                }
                _pool._requests.RemoveFirst();
                _pool.Dispatch(vehicle, trip);
            }
        }

        private int FindIdle(double required)
        {
            for (var vehicle = 0; vehicle < _vehicles.Length; vehicle++)
                if (_pool._activity[vehicle] == Activity.Idle && Fits(_vehicles[vehicle].Remaining, required))
                    return vehicle;
            return -1;
        }

        private bool Fits(double charge, double required) =>
            double.IsFinite(required) && charge >= required - _settings.RangeMetres * 1e-12;

        private void QueueCharges()
        {
            var needed = _pool._requests.Count - Charging - Waiting;
            for (var vehicle = 0; vehicle < _vehicles.Length && needed > 0; vehicle++)
            {
                if (_pool._activity[vehicle] != Activity.Idle) continue;
                _pool.Become(vehicle, Activity.ChargeQueue);
                _chargeQueue.Enqueue(vehicle);
                needed--;
            }
            StartCharges();
        }

        private void StartCharges()
        {
            while (Charging < _settings.ChargingSlots && _chargeQueue.TryDequeue(out var vehicle))
            {
                var battery = _vehicles[vehicle];
                battery.ChargeStart = _pool.Run.Now;
                var emptyFraction = (_settings.RangeMetres - battery.Remaining) / _settings.RangeMetres;
                battery.ChargeEnd = _pool.Run.AfterDelay(_settings.FullChargeSeconds * emptyFraction);
                Charging++;
                _pool.Become(vehicle, Activity.Charging);
                _pool.ScheduleEvent(battery.ChargeEnd, calendar => Charged(vehicle, calendar), CalendarEventKind.AgvCharged);
            }
        }

        private void Charged(int vehicle, Simulation calendar)
        {
            _vehicles[vehicle].Remaining = _settings.RangeMetres;
            Charging--;
            if (calendar.InspectsEvents) calendar.DescribeCurrentEvent($"Fin de recarga · AGV {vehicle + 1}");
            _pool.Become(vehicle, Activity.Idle);
            StartCharges();
            DispatchRequests();
            _pool.Run.DrainTransfers();
        }

        internal void TravelStarted(int vehicle, double length) => _vehicles[vehicle].OnLeg = length;

        internal void TravelFinished(int vehicle)
        {
            var battery = _vehicles[vehicle];
            battery.Remaining = Math.Max(0, battery.Remaining - battery.OnLeg);
            battery.OnLeg = 0;
        }

        internal double MeanPercent(double now)
        {
            var total = 0d;
            for (var vehicle = 0; vehicle < _vehicles.Length; vehicle++)
            {
                var battery = _vehicles[vehicle];
                var charge = battery.Remaining - Math.Max(0, battery.OnLeg - _pool._vehicles[vehicle].DistanceRemainingAt(now));
                if (_pool._activity[vehicle] == Activity.Charging)
                {
                    var duration = battery.ChargeEnd - battery.ChargeStart;
                    var fraction = duration > 0 ? Math.Clamp((now - battery.ChargeStart) / duration, 0, 1) : 1;
                    charge += (_settings.RangeMetres - battery.Remaining) * fraction;
                }
                total += Math.Clamp(charge / _settings.RangeMetres, 0, 1);
            }
            return total / _vehicles.Length * 100;
        }

        private sealed class Battery(double range)
        {
            internal double Remaining = range;
            internal double OnLeg;
            internal double ChargeStart, ChargeEnd;
        }
    }
}
