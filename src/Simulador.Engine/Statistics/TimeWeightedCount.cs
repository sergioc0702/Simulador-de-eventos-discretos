namespace Simulador.Engine.Statistics;

/// <summary>Event-based count mean from t=0, without an overflowing count × duration area.</summary>
internal struct TimeWeightedCount
{
    private long _value;
    private double _lastChange;
    private double _meanAtLastChange;
    internal long Maximum { get; private set; }

    internal void Set(double time, long value)
    {
        if (value == _value) return;
        _meanAtLastChange = MeanAt(time);
        _lastChange = time;
        _value = value;
        Maximum = Math.Max(Maximum, value);
    }

    internal readonly double MeanAt(double time)
    {
        if (time == 0) return 0;
        if (time == _lastChange || _value == _meanAtLastChange) return _meanAtLastChange;
        // Separate positive terms preserve short historical occupancy across a long empty tail.
        return Weighted(_meanAtLastChange, _lastChange, time) + Weighted(_value, time - _lastChange, time);
    }

    private static double Weighted(double value, double duration, double horizon)
    {
        if (value == 0 || duration == 0) return 0;
        var product = value * duration;
        // Product-first preserves tiny representable contributions; ratio-first avoids an
        // overflowing or subnormal intermediate product. Neither form alone covers both extremes.
        return double.IsNormal(product) ? product / horizon : value * (duration / horizon);
    }
}
