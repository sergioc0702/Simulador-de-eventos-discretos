using System.Collections.ObjectModel;

namespace Simulador.Model;

/// <summary>Frozen ordered node collection; all node definitions and routes are immutable.</summary>
public sealed class NetworkDefinition
{
    public ReadOnlyCollection<FlowNodeDefinition> Nodes { get; }

    public NetworkDefinition(params FlowNodeDefinition[] nodes)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        Nodes = Array.AsReadOnly((FlowNodeDefinition[])nodes.Clone());
    }

    public void Validate()
    {
        var byId = new Dictionary<string, FlowNodeDefinition>(StringComparer.Ordinal);
        foreach (var node in Nodes)
        {
            ArgumentNullException.ThrowIfNull(node);
            if (string.IsNullOrWhiteSpace(node.Id) || !byId.TryAdd(node.Id, node))
                throw new ArgumentException("Node IDs must be nonempty and unique.");
            ArgumentNullException.ThrowIfNull(node.Routing);
            switch (node)
            {
                case SourceNodeDefinition source:
                    ArgumentNullException.ThrowIfNull(source.Source);
                    source.Source.Validate();
                    break;
                case QueueNodeDefinition queue:
                    ArgumentNullException.ThrowIfNull(queue.Queue);
                    queue.Queue.Validate();
                    break;
                case ProcessorNodeDefinition processor:
                    ArgumentNullException.ThrowIfNull(processor.Processor);
                    processor.Processor.Validate();
                    break;
                case SinkNodeDefinition:
                    break;
                default:
                    throw new ArgumentException("Unsupported node definition.");
            }
        }

        foreach (var node in Nodes)
        {
            var routing = node.Routing;
            if (!Enum.IsDefined(routing.Rule)) throw new ArgumentOutOfRangeException(nameof(routing.Rule));
            if (node is SinkNodeDefinition)
            {
                if (routing.Routes.Count != 0) throw new ArgumentException("Sinks cannot have outgoing routes.");
                continue;
            }
            if (routing.Routes.Count == 0 || (routing.Rule == RoutingRule.Fixed && routing.Routes.Count != 1))
                throw new ArgumentException("Every non-sink needs routes; fixed routing requires exactly one.");
            var destinations = new HashSet<string>(StringComparer.Ordinal);
            var weightSum = 0d;
            foreach (var route in routing.Routes)
            {
                ArgumentNullException.ThrowIfNull(route);
                if (route.TargetId is null || !byId.TryGetValue(route.TargetId, out var target))
                    throw new ArgumentException($"Unknown destination from '{node.Id}'.");
                if (target is SourceNodeDefinition || target.Id == node.Id || !destinations.Add(target.Id))
                    throw new ArgumentException("Routes cannot target a source, self, or duplicate destination.");
                if (routing.Rule == RoutingRule.ShortestQueue && target is not QueueNodeDefinition)
                    throw new ArgumentException("Shortest-queue routing requires queue destinations.");
                if (!double.IsFinite(route.Weight) || route.Weight < 0)
                    throw new ArgumentOutOfRangeException(nameof(route.Weight));
                weightSum += route.Weight;
            }
            if (routing.Rule == RoutingRule.Weighted && (!double.IsFinite(weightSum) || weightSum <= 0))
                throw new ArgumentException("Weighted routing needs a positive finite total weight.");
        }
    }
}
