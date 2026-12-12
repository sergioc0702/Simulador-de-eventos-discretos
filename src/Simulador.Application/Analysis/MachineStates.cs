using Simulador.Application.Execution;
using Simulador.Engine;
using Simulador.Engine.Recording;
using Simulador.Model;

namespace Simulador.Application.Analysis;

public sealed record MachineStateKey(MachineLight State, string Label, string Color);
public sealed record MachineStateSlice(MachineStateKey Key, double Fraction);
public sealed record MachineStateRow(string Id, IReadOnlyList<MachineStateSlice> Slices);

public static class MachineStates
{
    public static IReadOnlyList<MachineStateKey> Keys { get; } = Array.AsReadOnly(new MachineStateKey[]
    {
        new(MachineLight.Working, "Procesando", "#2E8540"),
        new(MachineLight.SettingUp, "Preparando", "#B7791F"),
        new(MachineLight.Down, "Averiada", "#A32932"),
        new(MachineLight.Blocked, "Bloqueada", "#C05621"),
        new(MachineLight.OffShift, "Fuera de turno", "#CBD7DF"),
        new(MachineLight.Idle, "Libre", "#8FA3B1")
    });

    public static IReadOnlyList<MachineStateRow> From(NetworkSnapshot snapshot)
    {
        if (snapshot.Time <= 0) return [];
        return snapshot.Nodes.Where(node => node.Kind == FlowNodeKind.Processor).Select(node =>
        {
            var time = snapshot.Time;
            return Row(node.Id, Fractions(node.BusyTime / time, node.SetupTime / time, node.DownTime / time,
                node.BlockedTime / time, node.OffShiftTime / time));
        }).ToArray();
    }

    private static readonly Dictionary<MachineLight, int> StateIndex = Keys.Select((key, index) => (key.State, index))
        .ToDictionary(pair => pair.State, pair => pair.index);

    public static IReadOnlyList<MachineStateRow> From(ExperimentResult experiment, RunRecording? recording = null,
        NetworkDefinition? network = null)
    {
        if (experiment.Replications.Count == 0) return [];
        var windows = experiment.Replications.Select(replication => replication.Window).ToArray();
        var rows = new List<MachineStateRow>();
        var observed = experiment.RequestedReplications == 1 && recording is { SpansCutAt: null } && network is not null
            ? network.Nodes.OfType<ProcessorNodeDefinition>().Where(node => node.Processor.Capacity == 1)
                .Select(node => node.Id).ToHashSet(StringComparer.Ordinal)
            : null;
        for (var i = 0; i < windows[0].Nodes.Count; i++)
        {
            var element = windows[0].Nodes[i];
            if (element.Kind != FlowNodeKind.Processor) continue;
            if (observed?.Contains(element.Id) == true && ObservedRow(element.Id, recording!, windows[0].Start, windows[0].End) is { } exact)
            {
                rows.Add(exact);
                continue;
            }
            var totals = new double[Keys.Count];
            foreach (var window in windows)
            {
                var node = window.Nodes[i];
                var fractions = Fractions(node.Utilization, node.SetupFraction, node.DownFraction,
                    node.BlockedFraction, node.OffShiftFraction);
                for (var state = 0; state < totals.Length; state++) totals[state] += fractions[state];
            }
            for (var state = 0; state < totals.Length; state++) totals[state] /= windows.Length;
            rows.Add(Row(element.Id, totals));
        }
        return rows.AsReadOnly();
    }

    internal static MachineStateRow ForNode(NodeWindow node, double start, double end, RunRecording? recording)
    {
        if (recording is { SpansCutAt: null } && ObservedRow(node.Id, recording, start, end) is { } exact)
            return exact;
        return Row(node.Id, Fractions(node.Utilization, node.SetupFraction, node.DownFraction,
            node.BlockedFraction, node.OffShiftFraction));
    }

    private static MachineStateRow? ObservedRow(string id, RunRecording recording, double start, double end)
    {
        var spans = recording.Activity(id);
        var length = end - start;
        if (length <= 0 || spans.Count == 0 || spans[^1].End < end) return null;
        var totals = new double[Keys.Count];
        foreach (var span in spans)
        {
            var duration = Math.Min(end, span.End) - Math.Max(start, span.Start);
            if (duration > 0) totals[StateIndex[CourseCharts.Light(span.Activity)]] += duration / length;
        }
        return Row(id, totals);
    }

    private static double[] Fractions(double work, double setup, double down, double blocked, double offShift)
    {
        static double Valid(double value) => double.IsFinite(value) ? Math.Clamp(value, 0, 1) : 0;
        var fractions = new[] { Valid(work), Valid(setup), Valid(down), Valid(blocked), Valid(offShift), 0 };
        var total = fractions.Sum();
        // The counters can overlap, e.g. a blocked place while another place is processing.
        if (total > 1)
            for (var i = 0; i < fractions.Length - 1; i++) fractions[i] /= total;
        else fractions[^1] = 1 - total;
        return fractions;
    }

    private static MachineStateRow Row(string id, double[] fractions) => new(id,
        Array.AsReadOnly(Keys.Select((key, index) => new MachineStateSlice(key, fractions[index])).ToArray()));
}
