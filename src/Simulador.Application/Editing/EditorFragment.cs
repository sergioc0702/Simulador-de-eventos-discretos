using System.Collections.ObjectModel;
using Simulador.Model;

namespace Simulador.Application.Editing;

/// <summary>A frozen selection: only internal routes and relative visual positions.</summary>
public sealed class EditorFragment
{
    internal EditorFragment(FlowNodeDefinition[] nodes, Dictionary<string, NodePosition> positions, NodePosition origin)
    {
        Nodes = Array.AsReadOnly(nodes);
        Positions = new ReadOnlyDictionary<string, NodePosition>(positions);
        Origin = origin;
    }

    public ReadOnlyCollection<FlowNodeDefinition> Nodes { get; }
    public IReadOnlyDictionary<string, NodePosition> Positions { get; }
    public NodePosition Origin { get; }
}
