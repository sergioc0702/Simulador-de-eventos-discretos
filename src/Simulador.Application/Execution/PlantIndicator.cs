using Simulador.Application.Analysis;
using Simulador.Engine;
using Simulador.Model;

namespace Simulador.Application.Execution;

public sealed record PlantIndicator(NodeWindow Window, NodeSnapshot Current, double Seconds, double MeanTime,
    double IntervalSeconds, double IntervalRate, IReadOnlyList<MachineStateSlice> States)
{
    public DateTimeOffset? CalendarHour { get; init; }
    public long? CalendarCount { get; init; }
    public double Rate => Window.Transferred / Seconds * 3600;
}

public sealed partial class RunSession
{
    // Only immutable, published data is read here. A concurrent advance cannot change this window.
    public IReadOnlyList<PlantIndicator> Indicators(IReadOnlyCollection<string> ids)
    {
        var picture = _picture;
        var end = picture.Snapshot;
        if (ids.Count == 0 || picture.Start is not { } start || end.Time <= start.Time || end.IsFaulted) return [];
        var interval = picture.Interval is { Length: > 0 } last && last.Start >= start.Time ? last : null;
        var wanted = ids.ToHashSet(StringComparer.Ordinal);
        var cards = new List<PlantIndicator>();
        var recording = Recording;
        DateTimeOffset? hour = null;
        var counts = new Dictionary<string, long>();
        if (Project.Run.Calendar is { } calendar && recording is not null &&
            end.Nodes.Any(n => n.Kind == FlowNodeKind.Sink && wanted.Contains(n.Id)))
        {
            var offset = calendar.Start.TimeOfDay.TotalSeconds % 3600;
            var through = Math.Floor((end.Time + offset) / 3600) * 3600 - offset;
            if (through - 3600 >= start.Time && through <= (recording.PassagesCutAt ?? double.PositiveInfinity))
            {
                hour = calendar.Start.AddSeconds(through - 3600);
                var passages = recording.Passages;
                for (var i = passages.Count - 1; i >= 0; i--)
                {
                    var visit = passages[i];
                    if (visit.Entered < through - 3600) break;
                    if (visit.Entered < through && wanted.Contains(visit.NodeId))
                        counts[visit.NodeId] = counts.GetValueOrDefault(visit.NodeId) + 1;
                }
            }
        }
        for (var i = 0; i < end.Nodes.Count; i++)
        {
            var current = end.Nodes[i];
            if (!wanted.Contains(current.Id) || current.Kind == FlowNodeKind.Waypoint) continue;
            var before = start.Nodes[i];
            var node = WindowStatistics.NodeBetween(before, current, start.Time, end.Time);
            var mean = node.Kind switch
            {
                FlowNodeKind.Queue => WindowStatistics.EntityMean(current.MeanWaitingTime, current.DepartedCount,
                    before.MeanWaitingTime, before.DepartedCount),
                FlowNodeKind.Sink => WindowStatistics.EntityMean(current.MeanTimeInSystem, current.ReceivedCount,
                    before.MeanTimeInSystem, before.ReceivedCount),
                _ => double.NaN
            };
            var single = Project.Network.Nodes[i] is ProcessorNodeDefinition { Processor.Capacity: 1 };
            var states = node.Kind == FlowNodeKind.Processor
                ? MachineStates.ForNode(node, start.Time, end.Time, single ? recording : null).Slices : [];
            cards.Add(new(node, current, end.Time - start.Time, mean, interval?.Length ?? 0,
                interval is null ? double.NaN : interval.Nodes[i].Transferred / interval.Length * 3600, states)
            {
                CalendarHour = node.Kind == FlowNodeKind.Sink ? hour : null,
                CalendarCount = node.Kind == FlowNodeKind.Sink && hour.HasValue ? counts.GetValueOrDefault(node.Id) : null
            });
        }
        return cards.AsReadOnly();
    }
}
