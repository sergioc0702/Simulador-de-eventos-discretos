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

    /// <summary>Validates a portable group, including references and a position for each member.</summary>
    public static EditorFragment FromCell(NetworkDefinition network, ProjectLayout layout)
    {
        if (network.Nodes.Count == 0) throw new ArgumentException("Selecciona al menos un elemento para guardar la celda.");
        try { network.ValidateCell(); }
        catch (ArgumentException error)
        {
            throw new ArgumentException("Revisa los ajustes de la celda e incluye en la selección los objetos y atributos que utiliza. " + error.Message, error);
        }
        layout.Validate(network.Nodes.Select(node => node.Id));
        if (layout.Positions.Count != network.Nodes.Count)
            throw new ArgumentException("La celda necesita una posición por elemento. Vuelve a guardarla desde el editor.");
        return new EditorFragment(network.Nodes.ToArray(), new(layout.Positions, StringComparer.Ordinal), new(0, 0));
    }

    public ReadOnlyCollection<FlowNodeDefinition> Nodes { get; }
    public IReadOnlyDictionary<string, NodePosition> Positions { get; }
    public NodePosition Origin { get; }
}
