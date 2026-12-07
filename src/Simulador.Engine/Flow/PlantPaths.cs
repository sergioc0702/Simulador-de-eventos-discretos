using Simulador.Model;

namespace Simulador.Engine.Flow;

/// <summary>
/// Where a vehicle or operator is: a point and, when it stands on an aisle, the waypoints at its two
/// ends (-1 when an end is not a waypoint).
/// </summary>
internal readonly record struct PlantSpot(PlantPoint Point, int Before = -1, int After = -1);

/// <summary>A way across the plant: a polyline from a spot to the centre of an element.</summary>
internal sealed class PlantRoute
{
    private readonly PlantPoint[] _points;
    private readonly int[] _waypoints; // the waypoint at each corner, or -1
    private readonly double[] _along;  // metres from the start to each corner

    internal PlantRoute(PlantPoint[] points, int[] waypoints)
    {
        _points = points;
        _waypoints = waypoints;
        _along = new double[points.Length];
        for (var i = 1; i < points.Length; i++) _along[i] = _along[i - 1] + points[i - 1].DistanceTo(points[i]);
        Length = _along[^1];
    }

    internal static PlantRoute Straight(PlantPoint from, PlantPoint to) =>
        from == to ? new PlantRoute([to], [-1]) : new PlantRoute([from, to], [-1, -1]);

    internal double Length { get; }
    internal PlantPoint End => _points[^1];
    internal int SegmentCount => _points.Length - 1;
    internal RouteSegment SegmentAt(int index) => new(_points[index], _points[index + 1], _waypoints[index],
        _waypoints[index + 1], _points[index].DistanceTo(_points[index + 1]));

    /// <summary>The metres still to cover, measured like <see cref="SpotAt"/>.</summary>
    internal double Left(double done, double metres) =>
        _points.Length <= 2 ? Length * (1 - done) : Length - Math.Clamp(metres, 0, Length);

    /// <summary>
    /// The spot after <paramref name="done"/> of the time of a trip that covers <paramref name="metres"/>
    /// (a single stretch uses the fraction itself, as straight trips always did).
    /// </summary>
    internal PlantSpot SpotAt(double done, double metres)
    {
        if (_points.Length == 1 || done >= 1) return new PlantSpot(End);
        if (_points.Length == 2)
        {
            var (from, to) = (_points[0], _points[1]);
            return new PlantSpot(new PlantPoint(from.X + (to.X - from.X) * done, from.Y + (to.Y - from.Y) * done));
        }
        metres = Math.Clamp(metres, 0, Length);
        var corner = 0;
        while (corner < _points.Length - 2 && _along[corner + 1] <= metres) corner++;
        var (a, b) = (_points[corner], _points[corner + 1]);
        var part = (metres - _along[corner]) / (_along[corner + 1] - _along[corner]);
        return new PlantSpot(new PlantPoint(a.X + (b.X - a.X) * part, a.Y + (b.Y - a.Y) * part), _waypoints[corner], _waypoints[corner + 1]);
    }
}

/// <summary>
/// The aisles of the plant: waypoints joined by directed or two-way stretches. A trip goes from where it
/// is to a waypoint, along the shortest aisles to the waypoint nearest the destination and on to the
/// destination's centre. A spot on an aisle enters by the better of its two ends; any other spot, by
/// its nearest waypoint (lowest number on ties). Shortest paths are computed once per destination.
/// </summary>
internal sealed class PlantPaths
{
    private readonly PlantPoint[] _points;
    private readonly string[] _ids;
    private readonly List<(int From, double Length)>[] _incoming;
    private readonly HashSet<(int From, int To)> _exclusive = [];
    private readonly HashSet<(int From, int To)> _ruled = [];
    private readonly int[] _area; // waypoints joined by aisles share an area
    private readonly Dictionary<PlantPoint, int> _nearest = new();
    private readonly Dictionary<int, (double[] Metres, int[] Next)> _towards = new();

    internal PlantPaths(IReadOnlyList<WaypointNodeDefinition> waypoints, Func<string, PlantPoint> position)
    {
        var index = waypoints.Select((waypoint, i) => (waypoint.Id, i)).ToDictionary(pair => pair.Id, pair => pair.i, StringComparer.Ordinal);
        _ids = waypoints.Select(waypoint => waypoint.Id).ToArray();
        _points = _ids.Select(position).ToArray();
        _incoming = _points.Select(_ => new List<(int, double)>()).ToArray();
        var neighbours = _points.Select(_ => new List<int>()).ToArray();
        for (var from = 0; from < waypoints.Count; from++)
            foreach (var route in waypoints[from].Routing.Routes)
            {
                var to = index[route.TargetId];
                var length = _points[from].DistanceTo(_points[to]);
                neighbours[from].Add(to);
                neighbours[to].Add(from);
                _incoming[to].Add((from, length));
                if (!route.OneWay) _incoming[from].Add((to, length));
                if (route.OneWay || route.Exclusive)
                {
                    _ruled.Add(AisleKey(from, to));
                    if (length == 0) throw new ArgumentException($"Separa los puntos «{_ids[from]}» y «{_ids[to]}» para aplicar las reglas de tráfico.");
                }
                if (route.Exclusive) _exclusive.Add(AisleKey(from, to));
            }
        _area = Enumerable.Repeat(-1, _points.Length).ToArray();
        var pending = new Stack<int>();
        for (var start = 0; start < _points.Length; start++)
        {
            if (_area[start] >= 0) continue;
            _area[start] = start;
            pending.Push(start);
            while (pending.TryPop(out var waypoint))
                foreach (var next in neighbours[waypoint])
                    if (_area[next] < 0)
                    {
                        _area[next] = start;
                        pending.Push(next);
                    }
        }
    }

    /// <summary>Throws when two of <paramref name="places"/> cannot reach each other by the aisles.</summary>
    internal void CheckJoined(IReadOnlyList<(string Id, PlantPoint Point)> places)
    {
        for (var i = 1; i < places.Count; i++)
            if (_area[Nearest(places[i].Point)] != _area[Nearest(places[0].Point)])
                throw new ArgumentException($"'{places[0].Id}' and '{places[i].Id}' are not joined by aisles.");
    }

    internal bool HasTrafficRules => _ruled.Count != 0;
    private static (int From, int To) AisleKey(int from, int to) => from < to ? (from, to) : (to, from);
    internal bool IsExclusive(int from, int to) => _exclusive.Contains(AisleKey(from, to));

    internal bool HasTrafficOn(PlantRoute route)
    {
        for (var i = 0; i < route.SegmentCount; i++)
        {
            var leg = route.SegmentAt(i);
            if (_ruled.Contains(AisleKey(leg.FromWaypoint, leg.ToWaypoint))) return true;
        }
        return false;
    }

    internal double Length(PlantSpot from, PlantPoint to) => Best(from, to).Metres;

    internal PlantRoute Route(PlantSpot from, PlantPoint to)
    {
        var (entry, exit, metres) = Best(from, to);
        if (double.IsPositiveInfinity(metres))
            throw new InvalidOperationException($"No hay un camino permitido de «{_ids[Nearest(from.Point)]}» a «{_ids[exit]}». Revisa el sentido de los pasillos.");
        if (metres == 0) return new PlantRoute([to], [-1]);
        var points = new List<PlantPoint> { from.Point };
        var corners = new List<int> { -1 };
        void Add(PlantPoint point, int waypoint)
        {
            var previous = corners[^1];
            if (point == points[^1] && (!HasTrafficRules || previous < 0 || waypoint < 0 || previous == waypoint))
            {
                corners[^1] = Math.Max(previous, waypoint);
                return;
            }
            // Coincident waypoints can be distinct ends of regulated segments.
            points.Add(point);
            corners.Add(waypoint);
        }
        var next = Towards(exit).Next;
        for (var waypoint = entry; waypoint >= 0; waypoint = waypoint == exit ? -1 : next[waypoint]) Add(_points[waypoint], waypoint);
        Add(to, -1);
        return new PlantRoute(points.ToArray(), corners.ToArray());
    }

    private (int Entry, int Exit, double Metres) Best(PlantSpot from, PlantPoint to)
    {
        if (from.Point == to) return (-1, -1, 0);
        var exit = Nearest(to);
        var metres = Towards(exit).Metres;
        var (entry, best) = (-1, double.PositiveInfinity);
        foreach (var candidate in from.Before < 0 && from.After < 0 ? new[] { Nearest(from.Point) } : new[] { from.Before, from.After })
        {
            if (candidate < 0) continue;
            var length = from.Point.DistanceTo(_points[candidate]) + metres[candidate];
            if (length < best) (entry, best) = (candidate, length);
        }
        return (entry, exit, best + _points[exit].DistanceTo(to));
    }

    private int Nearest(PlantPoint point)
    {
        if (_nearest.TryGetValue(point, out var nearest)) return nearest;
        nearest = 0;
        for (var i = 1; i < _points.Length; i++)
            if (_points[i].DistanceTo(point) < _points[nearest].DistanceTo(point)) nearest = i;
        _nearest[point] = nearest;
        return nearest;
    }

    /// <summary>Metres from every waypoint to <paramref name="exit"/> and the next waypoint on the way (Dijkstra).</summary>
    private (double[] Metres, int[] Next) Towards(int exit)
    {
        if (_towards.TryGetValue(exit, out var known)) return known;
        var metres = Enumerable.Repeat(double.PositiveInfinity, _points.Length).ToArray();
        var next = Enumerable.Repeat(-1, _points.Length).ToArray();
        var queue = new PriorityQueue<int, (double, int)>();
        metres[exit] = 0;
        queue.Enqueue(exit, (0, exit));
        while (queue.TryDequeue(out var waypoint, out var priority))
        {
            if (priority.Item1 > metres[waypoint]) continue;
            foreach (var (neighbour, length) in _incoming[waypoint])
            {
                var through = metres[waypoint] + length;
                if (through >= metres[neighbour]) continue;
                metres[neighbour] = through;
                next[neighbour] = waypoint;
                queue.Enqueue(neighbour, (through, neighbour));
            }
        }
        return _towards[exit] = (metres, next);
    }
}

/// <summary>
/// One vehicle or operator: where it rests, or the route it follows and when it set off and arrives.
/// <see cref="Trip"/> changes when a trip starts or is cut short, so a stale arrival can be ignored.
/// </summary>
internal sealed class Traveller(PlantPoint home, double speed)
{
    private PlantSpot _spot = new(home); // where it rests, or the end of its route
    private PlantRoute? _route;
    internal int Trip { get; private set; }
    private TimedTrip? _timed;
    internal bool OnTheWay => _route is not null || _timed is not null;
    internal double Speed => speed;
    internal bool IsProtectedAt(double now) => _timed is not null && now < ArriveAt;
    internal bool IsWaitingForTraffic(double now) => _timed?.IsWaiting(now) == true;
    internal PlantSpot StartingSpot(double now) => IsProtectedAt(now) ? _spot : SpotAt(now);
    internal double DepartAt { get; private set; }
    internal double ArriveAt { get; private set; }

    internal PlantSpot SpotAt(double now)
    {
        if (_timed is { } timed) return timed.SpotAt(now);
        if (_route is null || now >= ArriveAt || ArriveAt <= DepartAt) return _spot;
        var elapsed = Math.Max(0, now - DepartAt);
        return _route.SpotAt(elapsed / (ArriveAt - DepartAt), elapsed * speed);
    }

    internal void Depart(PlantRoute route, double now, double arriveAt)
    {
        _route = route;
        _spot = new PlantSpot(route.End);
        DepartAt = now;
        ArriveAt = arriveAt;
        Trip++;
    }

    internal void DepartManaged(PlantRoute route, double now, AisleTraffic traffic)
    {
        if (!IsProtectedAt(now))
        {
            _timed = new(SpotAt(now).Point, now);
            DepartAt = now;
        }
        var timed = _timed!;
        traffic.Plan(timed, route, speed, now);
        _spot = new PlantSpot(timed.End);
        ArriveAt = timed.ArrivesAt;
        Trip++;
    }

    internal void Arrive() { _route = null; _timed = null; }

    internal double MovingTimeAt(double now) => _timed is { } timed ? timed.DistanceAt(now) / speed : Math.Min(now, ArriveAt) - DepartAt;

    internal double DistanceRemainingAt(double now)
    {
        if (_timed is { } timed) return timed.Length - timed.DistanceAt(now);
        if (_route is null || now >= ArriveAt || ArriveAt <= DepartAt) return 0;
        var elapsed = Math.Max(0, now - DepartAt);
        return _route.Left(elapsed / (ArriveAt - DepartAt), elapsed * speed);
    }

    /// <summary>Stops where it is now and returns the metres of the route it will not cover.</summary>
    internal double Stop(double now)
    {
        if (!OnTheWay || IsProtectedAt(now)) return 0;
        var left = DistanceRemainingAt(now);
        _spot = SpotAt(now);
        Arrive();
        Trip++;
        return left;
    }
}
