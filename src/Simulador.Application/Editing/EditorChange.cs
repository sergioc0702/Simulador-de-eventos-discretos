using Simulador.Model;

namespace Simulador.Application.Editing;

// Entries retain only affected immutable definitions, never a complete project or a run.
internal abstract record EditorChange
{
    public abstract SimulationProject Apply(SimulationProject project, bool forward);
}

internal sealed record MoveChange(string Id, NodePosition Before, NodePosition After) : EditorChange
{
    public override SimulationProject Apply(SimulationProject project, bool forward)
    {
        var positions = project.Layout!.Positions.ToDictionary();
        positions[Id] = forward ? After : Before;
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

internal sealed record NodeReplacement(FlowNodeDefinition Before, FlowNodeDefinition After);

internal sealed record NodeChange(
    FlowNodeDefinition? Before,
    FlowNodeDefinition? After,
    int Index,
    NodePosition? BeforePosition = null,
    NodePosition? AfterPosition = null,
    NodeReplacement[]? Incoming = null) : EditorChange
{
    public override SimulationProject Apply(SimulationProject project, bool forward)
    {
        var id = (Before ?? After)!.Id;
        var target = forward ? After : Before;
        var nodes = project.Network.Nodes.ToList();
        var currentIndex = nodes.FindIndex(node => node.Id == id);
        if (target is null) nodes.RemoveAt(currentIndex);
        else if (currentIndex >= 0) nodes[currentIndex] = target;
        else nodes.Insert(Index, target);

        if (Incoming is { Length: > 0 })
        {
            var replacements = Incoming.ToDictionary(item => item.Before.Id, item => forward ? item.After : item.Before, StringComparer.Ordinal);
            for (var i = 0; i < nodes.Count; i++)
                if (replacements.TryGetValue(nodes[i].Id, out var replacement)) nodes[i] = replacement;
        }

        var layout = project.Layout!;
        if (BeforePosition is not null || AfterPosition is not null)
        {
            var positions = layout.Positions.ToDictionary();
            if ((forward ? AfterPosition : BeforePosition) is { } position) positions[id] = position;
            else positions.Remove(id);
            layout = new ProjectLayout(positions);
        }
        return project with { Network = new NetworkDefinition(nodes.ToArray()), Layout = layout };
    }
}
