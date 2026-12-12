using System.Collections.ObjectModel;
using Simulador.Engine;
using Simulador.Engine.Recording;
using Simulador.Model;

namespace Simulador.Application.Analysis;

public sealed record GanttRow(string Id, IReadOnlyList<GanttBar> Bars);
public sealed record GanttBar(double Start, double End, MachineStateKey State, string? Stage = null);
public sealed record PartTrace(long EntityId, int Type, IReadOnlyList<TraceStep> Steps);
public sealed record TraceStep(string NodeId, double Entered, double? Left);
public sealed record Histogram(IReadOnlyList<HistogramBin> Bins, int Count, double Mean, double P50, double P90, double P95);
public sealed record HistogramBin(double From, double To, int Count);
public sealed record OutputRow(double Start, double End, IReadOnlyDictionary<int, long> Counts);
public sealed record OutputTable(double Period, double Horizon, double WarmUp, IReadOnlyList<int> Types, IReadOnlyList<OutputRow> Rows);
public sealed record FlowItem(string Id, int Depth, long Count);
public sealed record FlowDiagram(IReadOnlyList<FlowItem> Nodes, IReadOnlyList<FlowCount> Links);
public sealed record DistanceRow(string Id, FlowNodeKind Kind, double Metres, long Trips, double MetresPerTrip);

/// <summary>Exact course-chart data derived from an observed run.</summary>
public static class CourseCharts
{
    private static readonly Dictionary<MachineLight, MachineStateKey> StateKeys = MachineStates.Keys.ToDictionary(key => key.State);
    private static readonly IReadOnlyDictionary<int, long> EmptyCounts =
        new ReadOnlyDictionary<int, long>(new Dictionary<int, long>());

    public static IReadOnlyList<GanttRow> Gantt(RunRecording recording, IEnumerable<string> machineIds) =>
        Array.AsReadOnly(machineIds.Select(id => new GanttRow(id, Array.AsReadOnly(recording.Activity(id)
            .Select(span => new GanttBar(span.Start, span.End, StateKeys[Light(span.Activity)], span.Stage)).ToArray()))).ToArray());

    /// <summary>Subpixel activity shares a band. The highest share supplies its visible colour.</summary>
    public static IReadOnlyList<GanttBar> VisibleBars(IReadOnlyList<GanttBar> bars, double end, double width)
    {
        var limit = Math.Clamp((int)width, 1, 2_000);
        if (bars.Count <= 1 || end <= 0) return bars;
        if (bars.Count <= limit && bars.All(bar => (bar.End - bar.Start) / end * width >= 1)) return bars;

        var result = new List<GanttBar>(limit);
        var at = 0;
        Span<double> durations = stackalloc double[6];
        var states = new MachineStateKey?[durations.Length];
        for (var bucket = 0; bucket < limit; bucket++)
        {
            var start = end * (bucket / (double)limit);
            var stop = end * ((bucket + 1d) / limit);
            while (at < bars.Count && bars[at].End <= start) at++;
            if (at == bars.Count) break;
            var last = at;
            durations.Clear();
            for (var i = at; i < bars.Count && bars[i].Start < stop; i++)
            {
                var bar = bars[i];
                var state = (int)bar.State.State;
                durations[state] += Math.Min(bar.End, stop) - Math.Max(bar.Start, start);
                states[state] = bar.State;
                last = i;
            }
            var winner = 0;
            for (var i = 1; i < durations.Length; i++)
                if (durations[i] > durations[winner]) winner = i;
            if (durations[winner] == 0) continue;
            var from = Math.Max(start, bars[at].Start);
            var to = Math.Min(stop, bars[last].End);
            var stage = at == last ? bars[at].Stage : null;
            if (result.Count > 0 && result[^1].End == from && result[^1].State == states[winner] && result[^1].Stage == stage)
                result[^1] = result[^1] with { End = to };
            else result.Add(new(from, to, states[winner]!, stage));
        }
        return result.AsReadOnly();
    }

    internal static MachineLight Light(MachineActivity activity) => activity switch
    {
        MachineActivity.Working => MachineLight.Working,
        MachineActivity.SettingUp => MachineLight.SettingUp,
        MachineActivity.Blocked => MachineLight.Blocked,
        MachineActivity.Down => MachineLight.Down,
        MachineActivity.OffShift => MachineLight.OffShift,
        _ => MachineLight.Idle
    };

    public static PartTrace? Trace(RunRecording recording, long entityId)
    {
        var passages = recording.Passages.Where(step => step.EntityId == entityId).ToArray();
        if (passages.Length == 0) return null;
        var steps = passages.Select(step => new TraceStep(step.NodeId, step.Entered,
            double.IsNaN(step.Left) ? null : step.Left)).ToArray();
        return new PartTrace(entityId, passages[^1].Type, Array.AsReadOnly(steps));
    }

    public static long? LongestStay(RunRecording recording, double warmUp)
    {
        var longest = double.NegativeInfinity;
        long? entity = null;
        foreach (var part in recording.Completions)
        {
            var stay = part.Completed - part.Created;
            if (part.Completed < warmUp || stay <= longest) continue;
            (longest, entity) = (stay, part.EntityId);
        }
        return entity;
    }

    public static Histogram Histogram(IReadOnlyList<double> values)
    {
        var sorted = values.Where(double.IsFinite).Order().ToArray();
        if (sorted.Length == 0) return new([], 0, double.NaN, double.NaN, double.NaN, double.NaN);
        var min = sorted[0];
        var max = sorted[^1];
        var p50 = Percentile(sorted, 0.5);
        var p90 = Percentile(sorted, 0.9);
        var p95 = Percentile(sorted, 0.95);
        if (min == max) return new([new(min, max, sorted.Length)], sorted.Length, min, p50, p90, p95);

        // Work at half scale so a range spanning large values of opposite signs stays finite.
        var range = max * 0.5 - min * 0.5;
        var iqr = Percentile(sorted, 0.75) * 0.5 - Percentile(sorted, 0.25) * 0.5;
        var wanted = iqr > 0 ? Math.Ceiling(range / (iqr / Math.Cbrt(sorted.Length)) / 2)
            : Math.Ceiling(1 + Math.Log2(sorted.Length));
        var count = (int)Math.Clamp(wanted, 5, 40);
        var counts = new int[count];
        foreach (var value in sorted)
        {
            var index = range == 0 ? (value == max ? count - 1 : 0)
                : Math.Min(count - 1, (int)((value * 0.5 - min * 0.5) / range * count));
            counts[index]++;
        }
        var bins = counts.Select((number, index) => new HistogramBin(
            Interpolate(min, max, (double)index / count), Interpolate(min, max, (index + 1d) / count), number)).ToArray();
        var scale = Math.Max(Math.Abs(min), Math.Abs(max));
        var mean = sorted.Average(value => value / scale) * scale;
        return new(Array.AsReadOnly(bins), sorted.Length, mean, p50, p90, p95);
    }

    private static double Percentile(double[] sorted, double probability)
    {
        var position = (sorted.Length - 1) * probability;
        var index = (int)position;
        return Interpolate(sorted[index], sorted[Math.Min(index + 1, sorted.Length - 1)], position - index);
    }

    private static double Interpolate(double low, double high, double fraction) =>
        low * (1 - fraction) + high * fraction;

    public static OutputTable OutputByPeriod(RunRecording recording, double horizon, double warmUp)
    {
        if (horizon <= 0 || !double.IsFinite(horizon)) return new(0, 0, 0, [], []);
        var period = horizon < 7200 ? Math.Max(double.Epsilon, horizon / 20) : 3600;
        var intervals = horizon < 7200 ? 20 : Math.Ceiling(horizon / period);
        var through = Math.Min(horizon, Math.Min(recording.Time, recording.CompletionsCutAt ?? double.PositiveInfinity));
        var observedIntervals = Math.Min(intervals, Math.Ceiling(through / period));
        var totals = new SortedDictionary<double, Dictionary<int, long>>();
        var types = new SortedSet<int>();
        foreach (var part in recording.Completions)
        {
            if (part.Completed < warmUp || part.Completed >= horizon) continue;
            var index = Math.Min(intervals - 1, Math.Floor(part.Completed / period));
            observedIntervals = Math.Max(observedIntervals, index + 1);
            if (!totals.TryGetValue(index, out var row)) totals.Add(index, row = []);
            row[part.Type] = row.GetValueOrDefault(part.Type) + 1;
            types.Add(part.Type);
        }
        // A very long horizon can include more empty hours than can fit in a table.
        IEnumerable<double> indices = intervals <= 10_000
            ? Enumerable.Range(0, (int)observedIntervals).Select(index => (double)index) : totals.Keys;
        var rows = indices.Select(index => new OutputRow(Math.Min(through, index * period),
            Math.Min(through, Math.Min(horizon, (index + 1) * period)),
            totals.TryGetValue(index, out var row) ? new ReadOnlyDictionary<int, long>(row) : EmptyCounts)).ToArray();
        return new(period, horizon, warmUp, Array.AsReadOnly(types.ToArray()), Array.AsReadOnly(rows));
    }

    public static FlowDiagram Flow(RunRecording recording, NetworkDefinition network)
    {
        var links = recording.Flows;
        var measuresFrom = links.ToLookup(link => link.From, StringComparer.Ordinal);
        var measuresTo = links.ToLookup(link => link.To, StringComparer.Ordinal);
        var nodes = network.Nodes.Where(node => node is SourceNodeDefinition ||
            measuresTo.Contains(node.Id) || measuresFrom.Contains(node.Id)).ToArray();
        var indices = nodes.Select((node, index) => (node.Id, index)).ToDictionary(pair => pair.Id, pair => pair.index, StringComparer.Ordinal);
        var outgoing = nodes.Select(node => node.Routing.Routes.Where(route => indices.ContainsKey(route.TargetId))
            .Select(route => indices[route.TargetId]).ToArray()).ToArray();
        var depths = FlowDepths(outgoing, nodes);
        var items = nodes.Select((node, index) => new FlowItem(node.Id, depths[index], node is SourceNodeDefinition
            ? measuresFrom[node.Id].Sum(link => link.Count) : measuresTo[node.Id].Sum(link => link.Count))).ToArray();
        return new(Array.AsReadOnly(items), links);
    }

    // Ignore back edges for the layout, while retaining their counts in the diagram.
    private static int[] FlowDepths(int[][] outgoing, FlowNodeDefinition[] nodes)
    {
        var order = new List<int>(outgoing.Length);
        var seen = new bool[outgoing.Length];
        var stack = new Stack<(int Node, int Edge)>();
        foreach (var start in Enumerable.Range(0, nodes.Length).OrderBy(index => nodes[index] is not SourceNodeDefinition))
        {
            if (seen[start]) continue;
            stack.Push((start, 0));
            seen[start] = true;
            while (stack.TryPop(out var frame))
            {
                if (frame.Edge == outgoing[frame.Node].Length)
                {
                    order.Add(frame.Node);
                    continue;
                }
                stack.Push((frame.Node, frame.Edge + 1));
                var next = outgoing[frame.Node][frame.Edge];
                if (seen[next]) continue;
                seen[next] = true;
                stack.Push((next, 0));
            }
        }

        var rank = new int[outgoing.Length];
        for (var i = 0; i < order.Count; i++) rank[order[i]] = i;
        var depth = new int[outgoing.Length];
        for (var i = order.Count - 1; i >= 0; i--)
        {
            var node = order[i];
            foreach (var next in outgoing[node])
                if (rank[node] > rank[next]) depth[next] = Math.Max(depth[next], depth[node] + 1);
        }
        return depth;
    }

    public static IReadOnlyList<DistanceRow> Distances(NetworkSnapshot snapshot, NetworkDefinition? network = null)
    {
        var walkers = network?.Nodes.OfType<OperatorPoolNodeDefinition>().Where(node => node.Pool.WalkSpeed is not null)
            .Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        return Array.AsReadOnly(snapshot.Nodes.Where(node => node.Kind == FlowNodeKind.Transporters ||
            node.Kind == FlowNodeKind.Operators && (node.WalkTime > 0 || node.Distance > 0 || walkers?.Contains(node.Id) == true))
            .Select(node => new DistanceRow(node.Id, node.Kind, node.Distance, node.Trips,
                node.Trips > 0 ? node.Distance / node.Trips : double.NaN)).ToArray());
    }
}
