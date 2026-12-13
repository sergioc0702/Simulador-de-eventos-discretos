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
            Routing = node.Routing.With(node.Routing.Rule, node.Routing.Routes.Where(route => ids.Contains(route.TargetId)))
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
                Routing = node.Routing.With(node.Routing.Rule, node.Routing.Routes.Select(route => route with { TargetId = mapping[route.TargetId] }))
            };
            // Likewise a copied element sends with the copied transporter group when it was copied too.
            if (copy.Routing.TransporterId is { } fleet && mapping.TryGetValue(fleet, out var copiedFleet))
                copy = copy with { Routing = new RoutingDefinition(copy.Routing.Rule, copy.Routing.Routes.ToArray())
                    { TransporterId = copiedFleet, Expression = copy.Routing.Expression } };
            // A copied machine uses the copied group when the group was copied too, otherwise the original one.
            if (copy is ProcessorNodeDefinition { Processor.Operators: { } use } machine && mapping.TryGetValue(use.PoolId, out var pool))
                copy = machine with { Processor = machine.Processor with { Operators = use with { PoolId = pool } } };
            if (copy is ProcessorNodeDefinition m && m.Processor.Stages.Any(stage => stage.Team is not null))
                copy = m with { Processor = m.Processor with { Stages = m.Processor.Stages.Select(stage =>
                    stage.Team is { } team && mapping.TryGetValue(team.PoolId, out var mapped)
                        ? stage with { Team = team with { PoolId = mapped } } : stage).ToArray() } };
            if (copy is ProcessorNodeDefinition { Processor.Assembly: { } recipe } assembler && recipe.Parts.Any(p => p.Origin is not null))
                copy = assembler with { Processor = assembler.Processor with { Assembly = new AssemblyDefinition(recipe.OutputType,
                    recipe.Parts.Select(p => p.Origin is { } key && mapping.TryGetValue(key, out var mapped)
                        ? p with { Origin = mapped } : p).ToArray()) { KeepParts = recipe.KeepParts, PackIntoContainer = recipe.PackIntoContainer } } };
            // Logic blocks likewise take the copied resource and watch the copied element.
            copy = copy switch
            {
                AcquireNodeDefinition take when mapping.TryGetValue(take.Acquire.ResourceId, out var resource) =>
                    take with { Acquire = take.Acquire with { ResourceId = resource } },
                ReleaseNodeDefinition give when mapping.TryGetValue(give.Release.ResourceId, out var resource) =>
                    give with { Release = give.Release with { ResourceId = resource } },
                WaitNodeDefinition { Wait.WatchedId: { } watched } wait when mapping.TryGetValue(watched, out var copied) =>
                    wait with { Wait = wait.Wait with { WatchedId = copied } },
                _ => copy
            };
            edits[i] = new NodeEdit(null, RemapExpressions(copy, mapping), Current.Network.Nodes.Count + i, AfterPosition: position);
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
            if (ids.Contains(node.Id))
            {
                if (node is ResourceNodeDefinition) CheckTokenResource(node.Id, 0);
                edits.Add(new(node, null, i, BeforePosition: Current.Layout!.Positions[node.Id]));
                continue;
            }
            var updated = node;
            if (node.Routing.Routes.Any(route => ids.Contains(route.TargetId)))
                updated = updated with { Routing = node.Routing.With(node.Routing.Rule, node.Routing.Routes.Where(route => !ids.Contains(route.TargetId))) };
            // Elements of a removed transporter group hand over directly again.
            if (updated.Routing.TransporterId is { } fleet && ids.Contains(fleet))
                updated = updated with { Routing = new RoutingDefinition(updated.Routing.Rule, updated.Routing.Routes.ToArray())
                    { Expression = updated.Routing.Expression } };
            // Machines lose the operators of a removed group, so the plant stays runnable.
            if (updated is ProcessorNodeDefinition { Processor.Operators: { } use } machine && ids.Contains(use.PoolId))
                updated = machine with { Processor = machine.Processor with { Operators = null } };
            if (updated is ProcessorNodeDefinition m && m.Processor.Stages.Any(s => s.Team is { } t && ids.Contains(t.PoolId)))
                updated = m with { Processor = m.Processor with { Stages = m.Processor.Stages.Select(s =>
                    s.Team is { } team && ids.Contains(team.PoolId) ? s with { Team = null, Automatic = true } : s).ToArray() } };
            if (!ReferenceEquals(updated, node)) incoming.Add(new(node, updated));
        }
        var change = new NodeChange(edits.ToArray(), incoming.ToArray());
        var parameters = Current.Parameters;
        EditorChange result = parameters.Any(item => !item.IsFree && ids.Contains(item.NodeId))
            ? WithoutParameters(parameters.Where(item => item.IsFree || !ids.Contains(item.NodeId)).ToArray(), change)
            : change;
        // Milestones that start or end at a removed element go with it, in the same undoable step.
        var milestones = Current.Network.Milestones;
        if (milestones.Any(milestone => ids.Contains(milestone.FromId) || ids.Contains(milestone.ToId)))
            result = new MilestonesChange([.. milestones],
                milestones.Where(milestone => !ids.Contains(milestone.FromId) && !ids.Contains(milestone.ToId)).ToArray(), result);
        if (Current.Run.Calendar is { } calendar)
        {
            var updatedCalendar = calendar.WithoutMachines(ids);
            if (!ReferenceEquals(calendar, updatedCalendar)) result = new CalendarChange(calendar, updatedCalendar, result);
        }
        var board = Current.Dashboard;
        if (board.Pins.Any(ids.Contains) || board.Cards.Any(c => !c.Missing && ids.Contains(c.NodeId)))
            result = new DashboardChange(board, new DashboardSettings(
                board.Cards.Select(c => ids.Contains(c.NodeId) ? c with { Missing = true } : c),
                board.Pins.Where(id => !ids.Contains(id)), board.Tabs), result);
        Current = _history.Execute(Current, result);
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
