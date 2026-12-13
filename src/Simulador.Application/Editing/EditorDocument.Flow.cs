using Simulador.Model;

namespace Simulador.Application.Editing;

public sealed partial class EditorDocument
{
    // Structural reachability only. Conditions, schedules and resource contention are runtime concerns.
    public IEnumerable<(string Id, string Message)> FlowWarnings()
    {
        var nodes = Current.Network.Nodes.Where(n => n is not (WaypointNodeDefinition or OperatorPoolNodeDefinition
            or TransporterPoolNodeDefinition or ResourceNodeDefinition)).ToArray();
        var forward = nodes.ToDictionary(n => n.Id, _ => new List<string>(), StringComparer.Ordinal);
        var reverse = nodes.ToDictionary(n => n.Id, _ => new List<string>(), StringComparer.Ordinal);
        foreach (var node in nodes)
        {
            foreach (var route in node.Routing.Routes)
            {
                if (node.Routing.IsDisabled(route)) continue;
                if (!reverse.TryGetValue(route.TargetId, out var parents)) continue;
                forward[node.Id].Add(route.TargetId);
                parents.Add(node.Id);
            }
        }

        var fed = Reach(nodes.OfType<SourceNodeDefinition>(), forward);
        var drained = Reach(nodes.OfType<SinkNodeDefinition>(), reverse);
        foreach (var node in nodes)
        {
            if (node.ValveClosed)
                yield return (node.Id, "Válvula cerrada. Si quieres que pase líquido, desmarca «Válvula cerrada» y pulsa Aplicar.");
            if (!fed.Contains(node.Id))
                yield return (node.Id, "Ninguna entrada alcanza este elemento. Revisa las conexiones y los pesos de las rutas anteriores.");
            else if (!drained.Contains(node.Id) && forward[node.Id].Count > 0)
                yield return (node.Id, "No hay camino a una salida. Revisa si el circuito debe liberar piezas.");
        }

        static HashSet<string> Reach(IEnumerable<FlowNodeDefinition> roots, Dictionary<string, List<string>> links)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var pending = new Queue<string>();
            foreach (var root in roots)
                if (seen.Add(root.Id)) pending.Enqueue(root.Id);
            while (pending.TryDequeue(out var id))
                foreach (var next in links[id])
                    if (seen.Add(next)) pending.Enqueue(next);
            return seen;
        }
    }
}
