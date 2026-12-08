using Simulador.Model;

namespace Simulador.Application.Editing;

// Entries retain only affected immutable definitions, never a complete project or a run.
internal abstract record EditorChange
{
    public abstract SimulationProject Apply(SimulationProject project, bool forward);
}

internal readonly record struct PositionEdit(string Id, NodePosition Before, NodePosition After);

internal sealed record MoveChange(PositionEdit[] Edits) : EditorChange
{
    public override SimulationProject Apply(SimulationProject project, bool forward)
    {
        var positions = project.Layout!.Positions.ToDictionary();
        foreach (var edit in Edits) positions[edit.Id] = forward ? edit.After : edit.Before;
        return project with { Layout = new ProjectLayout(positions) };
    }
}

internal sealed record SettingsChange(string BeforeName, RunSettings BeforeRun, string AfterName, RunSettings AfterRun) : EditorChange
{
    public override SimulationProject Apply(SimulationProject project, bool forward) => project with
    {
        Name = forward ? AfterName : BeforeName,
        Run = forward ? AfterRun : BeforeRun
    };
}

internal sealed record CalendarChange(ProjectCalendar Before, ProjectCalendar After, EditorChange Inner) : EditorChange
{
    public override SimulationProject Apply(SimulationProject project, bool forward)
    {
        var changed = Inner.Apply(project, forward);
        return changed with { Run = changed.Run with { Calendar = forward ? After : Before } };
    }
}

internal sealed record TypesChange(EntityTypeDefinition[] Before, EntityTypeDefinition[] After) : EditorChange
{
    public override SimulationProject Apply(SimulationProject project, bool forward) => project with
    {
        Network = project.Network.WithTypes(forward ? After : Before)
    };
}

internal sealed record NodeReplacement(FlowNodeDefinition Before, FlowNodeDefinition After);

internal sealed record NodeEdit(
    FlowNodeDefinition? Before,
    FlowNodeDefinition? After,
    int Index,
    NodePosition? BeforePosition = null,
    NodePosition? AfterPosition = null);

internal sealed record NodeChange(NodeEdit[] Edits, NodeReplacement[]? Incoming = null) : EditorChange
{
    public override SimulationProject Apply(SimulationProject project, bool forward)
    {
        var affected = Edits.Select(edit => (edit.Before ?? edit.After)!.Id).ToHashSet(StringComparer.Ordinal);
        var targets = Edits.Where(edit => (forward ? edit.After : edit.Before) is not null).OrderBy(edit => edit.Index).ToArray();
        var replacements = Incoming?.ToDictionary(item => item.Before.Id, item => forward ? item.After : item.Before, StringComparer.Ordinal);
        var remaining = project.Network.Nodes.Where(node => !affected.Contains(node.Id));
        var removedCount = project.Network.Nodes.Count(node => affected.Contains(node.Id));
        var nodes = new FlowNodeDefinition[project.Network.Nodes.Count - removedCount + targets.Length];
        using var iterator = remaining.GetEnumerator();
        var nextTarget = 0;
        // Merge in original index order instead of inserting/shifting the array once per member.
        for (var i = 0; i < nodes.Length; i++)
        {
            if (nextTarget < targets.Length && targets[nextTarget].Index == i)
            {
                var edit = targets[nextTarget++];
                nodes[i] = (forward ? edit.After : edit.Before)!;
            }
            else
            {
                if (!iterator.MoveNext()) throw new InvalidOperationException("No se pudo restaurar el orden de los elementos.");
                var node = iterator.Current;
                nodes[i] = replacements?.GetValueOrDefault(node.Id) ?? node;
            }
        }

        var layout = project.Layout!;
        if (Edits.Any(edit => edit.BeforePosition is not null || edit.AfterPosition is not null))
        {
            var positions = layout.Positions.ToDictionary();
            foreach (var edit in Edits)
            {
                if (edit.BeforePosition is null && edit.AfterPosition is null) continue;
                var id = (edit.Before ?? edit.After)!.Id;
                if ((forward ? edit.AfterPosition : edit.BeforePosition) is { } position) positions[id] = position;
                else positions.Remove(id);
            }
            layout = new ProjectLayout(positions);
        }
        return project with { Network = project.Network.WithNodes(nodes), Layout = layout };
    }
}
