using Simulador.Engine;
using Simulador.Model;

namespace Simulador.Application.Execution;

/// <summary>What a series measures in each interval.</summary>
public enum SeriesKind { WorkInProcess, OutputsPerHour, Content, Utilization, Measure }

/// <summary>
/// A measure of the plant (<see cref="NodeId"/> null), of one element, or a project measure
/// (<see cref="SeriesKind.Measure"/>, whose name is in <see cref="NodeId"/>).
/// </summary>
public sealed record SeriesMeasure(SeriesKind Kind, string? NodeId = null)
{
    public string Label => Kind switch
    {
        SeriesKind.WorkInProcess => "En el sistema",
        SeriesKind.OutputsPerHour => "Salidas por hora",
        SeriesKind.Content => $"Contenido · {NodeId}",
        SeriesKind.Measure => $"Medida · {NodeId}",
        _ => $"Utilización · {NodeId}"
    };
}

/// <summary>
/// The run measured in <see cref="Intervals"/> equal intervals from 0 to the horizon (warm-up included):
/// <c>Values[measure][interval]</c> for the first <see cref="Count"/> intervals, the mean of
/// <see cref="Replications"/> replications (of those where it could be computed; NaN when none could).
/// Utilizations are fractions.
/// </summary>
public sealed class RunSeries
{
    public const int Intervals = 200;

    internal RunSeries(double horizon, IReadOnlyList<SeriesMeasure> measures, double[][] values, int count, int replications)
    {
        Horizon = horizon;
        Measures = measures;
        Count = count;
        Replications = replications;
        Values = Array.AsReadOnly(values.Select(row => (IReadOnlyList<double>)Array.AsReadOnly(row[..count])).ToArray());
    }

    public double Horizon { get; }
    public double Interval => Horizon / Intervals;
    /// <summary>Intervals measured so far: all of them once the run reaches the horizon.</summary>
    public int Count { get; }
    public int Replications { get; }
    public IReadOnlyList<SeriesMeasure> Measures { get; }
    public IReadOnlyList<IReadOnlyList<double>> Values { get; }

    public double Start(int interval) => Boundary(interval, Horizon);
    public double End(int interval) => Boundary(interval + 1, Horizon);

    /// <summary>The k-th limit: exactly the horizon for the last one.</summary>
    internal static double Boundary(int k, double horizon) => k >= Intervals ? horizon : horizon * k / Intervals;
}

/// <summary>
/// Records the series of one run: the clock is stopped at each interval limit (no events are added),
/// and the interval is measured from two snapshots. <see cref="MoveTo"/> replaces <c>RunUntil</c>.
/// </summary>
internal sealed class SeriesRecorder
{
    private readonly NetworkRun _run;
    private readonly double _horizon;
    private readonly MeasureSet? _measures;
    private readonly (int Node, SeriesKind Kind)[] _sources;
    private readonly double[][] _values;
    private readonly object _lock = new();
    private readonly Dictionary<(string Id, string Metric), double[]> _dashboard = [];
    private readonly List<(int Index, double[] Transfers)> _transfers = [];
    internal WindowStatistics? LastWindow { get; private set; }
    private NetworkSnapshot _previous;
    private int _count;

    public SeriesRecorder(NetworkRun run, double horizon, MeasureSet? measures = null, bool dashboard = false)
    {
        _run = run;
        _horizon = horizon;
        _measures = measures;
        _previous = run.GetSnapshot();
        var sources = new List<(int Node, SeriesKind Kind)> { (-1, SeriesKind.WorkInProcess), (-1, SeriesKind.OutputsPerHour) };
        for (var i = 0; i < _previous.Nodes.Count; i++)
        {
            var kind = _previous.Nodes[i].Kind;
            if (NodeKinds.HoldsParts(kind)) sources.Add((i, SeriesKind.Content));
            if (NodeKinds.MeasuresUtilization(kind)) sources.Add((i, SeriesKind.Utilization));
        }
        // Project measures come after the plant and element series; the index is the measure's.
        for (var i = 0; i < (measures?.Measures.Count ?? 0); i++) sources.Add((i, SeriesKind.Measure));
        _sources = sources.ToArray();
        Measures = Array.AsReadOnly(_sources.Select(source => source.Kind == SeriesKind.Measure
            ? new SeriesMeasure(SeriesKind.Measure, measures!.Measures[source.Node].Name)
            : new SeriesMeasure(source.Kind, source.Node < 0 ? null : _previous.Nodes[source.Node].Id)).ToArray());
        _values = _sources.Select(_ => new double[RunSeries.Intervals]).ToArray();
        if (!dashboard) return;
        for (int i = 0; i < Measures.Count; i++)
        {
            var measure = Measures[i];
            if (measure.Kind is SeriesKind.Content or SeriesKind.Utilization)
                _dashboard[(measure.NodeId!, measure.Kind == SeriesKind.Content ? "Mean" : "Use")] = _values[i];
        }
        for (int i = 0; i < _previous.Nodes.Count; i++)
        {
            var node = _previous.Nodes[i];
            if (!NodeKinds.PassesParts(node.Kind)) continue;
            var transfers = new double[RunSeries.Intervals];
            _transfers.Add((i, transfers));
            _dashboard[(node.Id, "Count")] = transfers;
        }
    }

    public IReadOnlyList<SeriesMeasure> Measures { get; }

    /// <summary>The limit that closes the next interval, or +∞ once all are recorded.</summary>
    public double NextTime => _count < RunSeries.Intervals ? RunSeries.Boundary(_count + 1, _horizon) : double.PositiveInfinity;

    /// <summary>Records every interval that ends at or before <paramref name="time"/>; the clock stays at the last limit.</summary>
    public void RecordThrough(double time, CancellationToken cancellationToken = default)
    {
        while (NextTime <= time)
        {
            _run.RunUntil(NextTime, cancellationToken);
            Record();
        }
    }

    /// <summary>Runs until <paramref name="time"/> (as <c>RunUntil</c>), recording the intervals on the way.</summary>
    public void MoveTo(double time, CancellationToken cancellationToken = default)
    {
        RecordThrough(time, cancellationToken);
        _run.RunUntil(time, cancellationToken);
    }

    /// <summary>The intervals recorded so far, for one replication.</summary>
    public RunSeries Snapshot()
    {
        lock (_lock) return new RunSeries(_horizon, Measures, _values, _count, 1);
    }

    /// <summary>The values of the finished run (all intervals).</summary>
    public double[][] Values => _values;

    // Copy only the selected series, excluding partial intervals and unpublished activity.
    internal double[] ReadDashboard(string id, string metric, double warmUp, double now)
    {
        var rate = metric is "Rate" or "Interval";
        if (!_dashboard.TryGetValue((id, rate ? "Count" : metric), out var row) || _horizon <= 0) return [];
        lock (_lock)
        {
            int start = 0, end = _count;
            while (start < end && RunSeries.Boundary(start, _horizon) < warmUp) start++;
            while (end > start && RunSeries.Boundary(end, _horizon) > now) end--;
            var copy = row[start..end];
            if (rate)
                for (int i = 0; i < copy.Length; i++) copy[i] = copy[i] / (_horizon / RunSeries.Intervals) * 3600;
            return copy;
        }
    }

    private void Record()
    {
        var snapshot = _run.GetSnapshot();
        var window = WindowStatistics.Between(_previous, snapshot);
        LastWindow = window;
        lock (_lock)
        {
            for (var m = 0; m < _sources.Length; m++)
            {
                var (node, kind) = _sources[m];
                _values[m][_count] = kind switch
                {
                    SeriesKind.WorkInProcess => window.MeanWorkInProcess,
                    SeriesKind.OutputsPerHour => window.ThroughputPerHour,
                    SeriesKind.Content => window.Nodes[node].MeanContent,
                    SeriesKind.Measure => _measures!.Evaluate(node, window, snapshot),
                    _ => window.Nodes[node].Utilization
                };
            }
            foreach (var (index, transfers) in _transfers) transfers[_count] = window.Nodes[index].Transferred;
            _count++;
        }
        _previous = snapshot;
    }
}

/// <summary>
/// Mean of the series of finished replications. They are added in replication order whatever order they
/// finish in, so the result does not depend on the scheduling; only the out-of-order ones wait.
/// </summary>
internal sealed class SeriesSum(double horizon)
{
    private readonly Dictionary<int, double[][]?> _pending = [];
    private IReadOnlyList<SeriesMeasure>? _measures;
    private double[][]? _sum;
    // Replications that had a value in each cell: a measure may not exist in some intervals.
    private int[][]? _counts;
    private int _next, _added;

    /// <summary>Replication <paramref name="index"/> ended; null when it did not finish (failed or cancelled).</summary>
    public void Add(int index, IReadOnlyList<SeriesMeasure> measures, double[][]? values)
    {
        lock (_pending)
        {
            _measures ??= measures;
            _pending[index] = values;
            while (_pending.Remove(_next, out var next))
            {
                Accumulate(next);
                _next++;
            }
        }
    }

    public RunSeries? Result()
    {
        lock (_pending)
        {
            // Replications that were never started leave gaps: the rest are added in order.
            foreach (var index in _pending.Keys.Order().ToArray())
            {
                Accumulate(_pending[index]);
                _pending.Remove(index);
            }
            if (_sum is null || _measures is null) return null;
            var mean = _sum.Select((row, m) => row.Select((value, i) => _counts![m][i] > 0 ? value / _counts[m][i] : double.NaN).ToArray()).ToArray();
            return new RunSeries(horizon, _measures, mean, RunSeries.Intervals, _added);
        }
    }

    private void Accumulate(double[][]? values)
    {
        if (values is null) return;
        _sum ??= values.Select(row => new double[row.Length]).ToArray();
        _counts ??= values.Select(row => new int[row.Length]).ToArray();
        for (var m = 0; m < values.Length; m++)
            for (var i = 0; i < values[m].Length; i++)
            {
                if (!double.IsFinite(values[m][i])) continue;
                _sum[m][i] += values[m][i];
                _counts[m][i]++;
            }
        _added++;
    }
}
