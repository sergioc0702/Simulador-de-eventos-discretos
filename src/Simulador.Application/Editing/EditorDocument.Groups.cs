using Simulador.Model;

namespace Simulador.Application.Editing;

public sealed partial class EditorDocument
{
    public EditorFragment CopyNodes(IEnumerable<string> nodeIds)
    {
        var ids = ExistingIds(nodeIds);
        if (ids.Count == 0) throw new ArgumentException("Selecciona al menos un elemento para copiar.");
        var nodes = Current.Network.Nodes.Where(node => ids.Contains(node.Id)).Select(node => node with
        {
            Routing = new RoutingDefinition(node.Routing.Rule, node.Routing.Routes.Where(route => ids.Contains(route.TargetId)).ToArray())
        }).ToArray();
        var origin = new NodePosition(ids.Min(id => Current.Layout!.Positions[id].X), ids.Min(id => Current.Layout!.Positions[id].Y));
        var positions = ids.ToDictionary(id => id, id => new NodePosition(Current.Layout!.Positions[id].X - origin.X, Current.Layout.Positions[id].Y - origin.Y), StringComparer.Ordinal);
        return new EditorFragment(nodes, positions, origin);
    }

    public IReadOnlyList<string> Paste(EditorFragment fragment, NodePosition origin)
    {
        ArgumentNullException.ThrowIfNull(fragment);
        origin.Validate();
        var reserved = Current.Network.Nodes.Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        var mapping = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var node in fragment.Nodes)
        {
            var prefix = node.Id + "_copia";
            var id = prefix;
            var number = 2;
            while (!reserved.Add(id)) id = prefix + "_" + number++;
            mapping.Add(node.Id, id);
        }

        var edits = new NodeEdit[fragment.Nodes.Count];
        for (var i = 0; i < edits.Length; i++)
        {
            var node = fragment.Nodes[i];
            var relative = fragment.Positions[node.Id];
            var position = new NodePosition(origin.X + relative.X, origin.Y + relative.Y);
            position.Validate();
            var copy = node with
            {
                Id = mapping[node.Id],
                Routing = new RoutingDefinition(node.Routing.Rule, node.Routing.Routes.Select(route => route with { TargetId = mapping[route.TargetId] }).ToArray())
            };
            edits[i] = new NodeEdit(null, copy, Current.Network.Nodes.Count + i, AfterPosition: position);
        }
        Current = _history.Execute(Current, new NodeChange(edits));
        return Array.AsReadOnly(fragment.Nodes.Select(node => mapping[node.Id]).ToArray());
    }

    public void MoveNodes(IReadOnlyDictionary<string, NodePosition> positions)
    {
        ArgumentNullException.ThrowIfNull(positions);
        var byId = Current.Network.Nodes.Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        var edits = new List<PositionEdit>(positions.Count);
        foreach (var pair in positions)
        {
            if (!byId.Contains(pair.Key)) throw new ArgumentException("No se encontró el elemento.");
            pair.Value.Validate();
            var before = Current.Layout!.Positions[pair.Key];
            if (before != pair.Value) edits.Add(new(pair.Key, before, pair.Value));
        }
        if (edits.Count > 0) Current = _history.Execute(Current, new MoveChange(edits.ToArray()));
    }

    public void RemoveNodes(IEnumerable<string> nodeIds)
    {
        var ids = ExistingIds(nodeIds);
        if (ids.Count == 0) return;
        var edits = new List<NodeEdit>(ids.Count);
        var incoming = new List<NodeReplacement>();
        for (var i = 0; i < Current.Network.Nodes.Count; i++)
        {
            var node = Current.Network.Nodes[i];
            if (ids.Contains(node.Id)) edits.Add(new(node, null, i, BeforePosition: Current.Layout!.Positions[node.Id]));
            else if (node.Routing.Routes.Any(route => ids.Contains(route.TargetId)))
                incoming.Add(new(node, node with { Routing = new RoutingDefinition(node.Routing.Rule, node.Routing.Routes.Where(route => !ids.Contains(route.TargetId)).ToArray()) }));
        }
        Current = _history.Execute(Current, new NodeChange(edits.ToArray(), incoming.ToArray()));
    }

    private HashSet<string> ExistingIds(IEnumerable<string> nodeIds)
    {
        ArgumentNullException.ThrowIfNull(nodeIds);
        var ids = nodeIds.ToHashSet(StringComparer.Ordinal);
        var existing = Current.Network.Nodes.Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        if (!ids.IsSubsetOf(existing)) throw new ArgumentException("La selección contiene elementos que no existen.");
        return ids;
    }
}
