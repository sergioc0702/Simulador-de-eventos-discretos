using Simulador.Model;

namespace Simulador.Engine.Flow;

/// <summary>
/// Converts between clock time and time inside the periods of a cycle that repeats from 0. A period is
/// [start, end): work that reaches exactly the end of a period lands at the start of the next one.
/// </summary>
internal sealed class WorkClock
{
    private readonly double _cycle;
    private readonly double _perCycle;
    private readonly double[] _starts;
    private readonly double[] _ends;
    /// <summary>Work in the cycle before each period starts.</summary>
    private readonly double[] _before;

    internal WorkClock(ShiftDefinition schedule)
    {
        _cycle = schedule.Cycle;
        _starts = schedule.Periods.Select(period => period.Start).ToArray();
        _ends = schedule.Periods.Select(period => period.End).ToArray();
        _before = new double[_starts.Length];
        for (var i = 1; i < _starts.Length; i++) _before[i] = _before[i - 1] + (_ends[i - 1] - _starts[i - 1]);
        _perCycle = _before[^1] + (_ends[^1] - _starts[^1]);
    }

    /// <summary>Seconds of work in [0, <paramref name="time"/>).</summary>
    internal double WorkBefore(double time)
    {
        var (cycles, rest) = Split(time);
        var i = LastStartingBy(rest);
        var within = i < 0 ? 0 : _before[i] + Math.Min(rest - _starts[i], _ends[i] - _starts[i]);
        return cycles * _perCycle + within;
    }

    internal bool IsWorking(double time)
    {
        var (_, rest) = Split(time);
        var i = LastStartingBy(rest);
        return i >= 0 && rest < _ends[i];
    }

    /// <summary><paramref name="time"/> if it is inside a period; otherwise the start of the next one.</summary>
    internal double Next(double time) => IsWorking(time) ? time : Math.Max(time, At(WorkBefore(time)));

    /// <summary>The working instant <paramref name="work"/> seconds of work after <paramref name="time"/>.</summary>
    internal double Add(double time, double work) => work <= 0 ? Next(time) : Math.Max(time, At(WorkBefore(time) + work));

    /// <summary>The first working instant at which <paramref name="work"/> seconds of work have passed since 0.</summary>
    private double At(double work)
    {
        var cycles = Math.Floor(work / _perCycle);
        var rest = work - cycles * _perCycle;
        // The first period that ends after rest, so that the end of one period means the start of the next.
        int low = 0, high = _starts.Length;
        while (low < high)
        {
            var middle = (low + high) >>> 1;
            if (_before[middle] + (_ends[middle] - _starts[middle]) > rest) high = middle; else low = middle + 1;
        }
        if (low == _starts.Length) return (cycles + 1) * _cycle + _starts[0];
        return cycles * _cycle + _starts[low] + Math.Max(0, rest - _before[low]);
    }

    private (double Cycles, double Within) Split(double time)
    {
        var cycles = Math.Floor(time / _cycle);
        return (cycles, Math.Max(0, time - cycles * _cycle));
    }

    /// <summary>The last period that starts at or before <paramref name="rest"/>, or −1.</summary>
    private int LastStartingBy(double rest)
    {
        int low = 0, high = _starts.Length;
        while (low < high)
        {
            var middle = (low + high) >>> 1;
            if (_starts[middle] <= rest) low = middle + 1; else high = middle;
        }
        return low - 1;
    }
}
