using Simulador.Model;

namespace Simulador.Engine.Flow;

/// <summary>Reservations are shared by every walker and vehicle. Waiting takes place before entering a segment.</summary>
internal sealed class AisleTraffic(PlantPaths paths)
{
    private readonly Dictionary<(int From, int To), List<Reservation>> _byAisle = new();

    internal void Plan(TimedTrip trip, PlantRoute route, double speed, double now)
    {
        for (var i = 0; i < route.SegmentCount; i++)
        {
            var leg = route.SegmentAt(i);
            if (leg.Length == 0) continue;
            var duration = leg.Length / speed;
            var start = trip.ArrivesAt;
            if (paths.IsExclusive(leg.FromWaypoint, leg.ToWaypoint))
                start = Reserve(leg.FromWaypoint, leg.ToWaypoint, start, duration, now);
            trip.Append(leg, start, EndAt(start, duration));
        }
    }

    private double Reserve(int from, int to, double start, double duration, double now)
    {
        var key = from < to ? (from, to) : (to, from);
        if (!_byAisle.TryGetValue(key, out var reservations)) _byAisle.Add(key, reservations = []);
        var expired = 0;
        while (expired < reservations.Count && reservations[expired].End <= now) expired++;
        if (expired != 0) reservations.RemoveRange(0, expired);

        var index = 0;
        while (index < reservations.Count && EndAt(start, duration) > reservations[index].Start)
        {
            start = Math.Max(start, reservations[index].End);
            index++;
        }
        reservations.Insert(index, new(start, EndAt(start, duration)));
        return start;
    }

    private static double EndAt(double start, double duration)
    {
        var end = start + duration;
        if (!double.IsFinite(end) || end <= start)
            throw new InvalidOperationException("La velocidad o la longitud del tramo impiden avanzar el reloj. Revisa el pasillo.");
        return end;
    }

    private readonly record struct Reservation(double Start, double End);
}

internal readonly record struct RouteSegment(PlantPoint From, PlantPoint To, int FromWaypoint, int ToWaypoint, double Length);

/// <summary>Moving legs with waiting gaps in between. An already planned trip can be extended from its endpoint.</summary>
internal sealed class TimedTrip(PlantPoint origin, double startsAt)
{
    private readonly List<TimedLeg> _legs = [];
    internal PlantPoint End { get; private set; } = origin;
    internal double ArrivesAt { get; private set; } = startsAt;
    internal double Length { get; private set; }

    internal void Append(RouteSegment segment, double start, double end)
    {
        _legs.Add(new(segment, start, end, Length));
        End = segment.To;
        ArrivesAt = end;
        Length += segment.Length;
    }

    internal PlantSpot SpotAt(double time)
    {
        if (LegAt(time) is not { } leg) return new(End);
        var fraction = leg.Fraction(time);
        var segment = leg.Segment;
        return new(new PlantPoint(segment.From.X + (segment.To.X - segment.From.X) * fraction,
            segment.From.Y + (segment.To.Y - segment.From.Y) * fraction), segment.FromWaypoint, segment.ToWaypoint);
    }

    internal double DistanceAt(double time) => LegAt(time) is { } leg
        ? leg.PreviousMetres + leg.Segment.Length * leg.Fraction(time) : Length;

    internal bool IsWaiting(double time) => LegAt(time) is { } leg && time < leg.Start;

    private TimedLeg? LegAt(double time)
    {
        var lo = 0;
        var hi = _legs.Count;
        while (lo < hi)
        {
            var mid = lo + (hi - lo) / 2;
            if (_legs[mid].End <= time) lo = mid + 1;
            else hi = mid;
        }
        return lo < _legs.Count ? _legs[lo] : null;
    }

    private readonly record struct TimedLeg(RouteSegment Segment, double Start, double End, double PreviousMetres)
    {
        internal double Fraction(double time) => Math.Clamp((time - Start) / (End - Start), 0, 1);
    }
}
