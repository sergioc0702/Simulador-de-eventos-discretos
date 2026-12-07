using Simulador.Model;

namespace Simulador.Application.Editing;

public sealed partial class EditorDocument
{
    public void SetTables(IReadOnlyList<GlobalTable> tables)
    {
        var network = Current.Network.WithTables(tables);
        var proposed = Current with { Network = network };
        foreach (var source in network.Nodes.OfType<SourceNodeDefinition>())
            if (source.Source.TableName is { } name) network.FindTable(name).AsArrivals();
        foreach (var node in network.Nodes) network.ValidateNodeExpressions(node);
        Execution.MeasureSet.Validate(proposed);
        Current = _history.Execute(Current, new TablesChange(Current.Network.Tables, network.Tables));
    }

    public void SetSourceTable(string id, string? name)
    {
        var node = Current.Network.Nodes.OfType<SourceNodeDefinition>().FirstOrDefault(source => source.Id == id)
            ?? throw new ArgumentException("Selecciona una entrada de la planta.");
        if (name is not null) Current.Network.FindTable(name).AsArrivals();
        ReplaceNode(node with { Source = node.Source with { TableName = name, Table = null, Schedule = null } });
    }
}

internal sealed record TablesChange(IReadOnlyList<GlobalTable> Before, IReadOnlyList<GlobalTable> After) : EditorChange
{
    public override SimulationProject Apply(SimulationProject project, bool forward) =>
        project with { Network = project.Network.WithTables(forward ? After : Before) };
}
