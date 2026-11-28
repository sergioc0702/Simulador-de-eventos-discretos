using Simulador.Model;

namespace Simulador.Application.Editing;

public sealed class EditorDocument
{
    private readonly EditorHistory _history;
    public EditorDocument(SimulationProject project, int historyCapacity = 100)
    {
        ArgumentNullException.ThrowIfNull(project);
        project.Validate();
        _history = new EditorHistory(historyCapacity);
        var positions = project.Layout?.Positions.ToDictionary() ?? new Dictionary<string, NodePosition>(StringComparer.Ordinal);
        var columns = Math.Max(4, (int)Math.Ceiling(Math.Sqrt(project.Network.Nodes.Count)));
        for (var i = 0; i < project.Network.Nodes.Count; i++)
            positions.TryAdd(project.Network.Nodes[i].Id, new(40 + i % columns * 190, 80 + i / columns * 150));
        Current = project with { Layout = new ProjectLayout(positions) };
    }
    public static EditorDocument New() => new(new SimulationProject("Planta sin título", new NetworkDefinition(), new RunSettings(40)));
    public SimulationProject Current { get; private set; }
    public bool IsDirty => _history.IsDirty;
    public int UndoCount => _history.UndoCount;
    public int RedoCount => _history.RedoCount;
    public bool CanUndo => UndoCount > 0;
    public bool CanRedo => RedoCount > 0;

    public bool Undo()
    {
        if (!CanUndo) return false;
        Current = _history.Undo(Current);
        return true;
    }

    public bool Redo()
    {
        if (!CanRedo) return false;
        Current = _history.Redo(Current);
        return true;
    }

    public string AddNode(FlowNodeKind kind, NodePosition position)
    {
        position.Validate();
        var prefix = kind switch
        {
            FlowNodeKind.Source => "entrada", FlowNodeKind.Queue => "cola", FlowNodeKind.Processor => "maquina",
            FlowNodeKind.Sink => "salida", _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        var ids = Current.Network.Nodes.Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        var number = 1;
        while (ids.Contains($"{prefix}_{number}")) number++;
        var id = $"{prefix}_{number}";
        FlowNodeDefinition node = kind switch
        {
            FlowNodeKind.Source => new SourceNodeDefinition(id, new SourceDefinition(0, 10, 4), RoutingDefinition.None),
            FlowNodeKind.Queue => new QueueNodeDefinition(id, new QueueDefinition(), RoutingDefinition.None),
            FlowNodeKind.Processor => new ProcessorNodeDefinition(id, new ProcessorDefinition(4), RoutingDefinition.None),
            _ => new SinkNodeDefinition(id)
        };
        Current = _history.Execute(Current, new NodeChange(null, node, Current.Network.Nodes.Count, AfterPosition: position));
        return id;
    }

    public void MoveNode(string id, NodePosition position)
    {
        GetNode(id);
        position.Validate();
        if (Current.Layout!.Positions[id] == position) return;
        Current = _history.Execute(Current, new MoveChange(id, Current.Layout.Positions[id], position));
    }

    public void Connect(string sourceId, string targetId)
    {
        var source = GetNode(sourceId);
        var target = GetNode(targetId);
        if (sourceId == targetId || source is SinkNodeDefinition || target is SourceNodeDefinition)
            throw new ArgumentException("Conecta una salida de origen con una entrada compatible, sin unir el nodo consigo mismo.");
        if (source.Routing.Routes.Any(route => route.TargetId == targetId)) throw new ArgumentException("La conexión ya existe.");
        if (source.Routing.Rule == RoutingRule.ShortestQueue && target is not QueueNodeDefinition)
            throw new ArgumentException("La regla de cola más corta necesita una cola como destino.");
        var rule = source.Routing.Rule == RoutingRule.Fixed && source.Routing.Routes.Count > 0 ? RoutingRule.RoundRobin : source.Routing.Rule;
        ReplaceNode(source with { Routing = new RoutingDefinition(rule, [.. source.Routing.Routes, new RouteDefinition(targetId)]) });
    }

    public void RemoveNode(string id)
    {
        var removed = GetNode(id);
        var incoming = Current.Network.Nodes.Where(node => node.Routing.Routes.Any(route => route.TargetId == id))
            .Select(node => new NodeReplacement(node,
                node with { Routing = new RoutingDefinition(node.Routing.Rule, node.Routing.Routes.Where(route => route.TargetId != id).ToArray()) })).ToArray();
        Current = _history.Execute(Current, new NodeChange(removed, null, Current.Network.Nodes.IndexOf(removed),
            BeforePosition: Current.Layout!.Positions[id], Incoming: incoming));
    }

    public void ReplaceNode(FlowNodeDefinition replacement)
    {
        ArgumentNullException.ThrowIfNull(replacement);
        var original = GetNode(replacement.Id);
        if (original.GetType() != replacement.GetType()) throw new ArgumentException("El tipo de elemento no puede cambiar.");
        if (SameConfiguration(original, replacement)) return;
        Current = _history.Execute(Current, new NodeChange(original, replacement, Current.Network.Nodes.IndexOf(original)));
    }

    public void SetProject(string name, RunSettings settings)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        settings.Validate();
        if (Current.Name != name || Current.Run != settings)
            Current = _history.Execute(Current, new SettingsChange(Current.Name, Current.Run, name, settings));
    }
    public void MarkSaved(SimulationProject snapshot)
    {
        if (ReferenceEquals(snapshot, Current)) _history.MarkSaved();
    }
    public IReadOnlyList<string> Validate()
    {
        var errors = Current.Network.Nodes.Where(node => node is not SinkNodeDefinition && node.Routing.Routes.Count == 0)
            .Select(node => $"{node.Id}: conecta al menos un destino.").ToList();
        if (errors.Count == 0)
        {
            try { Current.Validate(); }
            catch (ArgumentException error) { errors.Add(error.Message); }
        }
        return errors;
    }
    private FlowNodeDefinition GetNode(string id) => Current.Network.Nodes.FirstOrDefault(node => node.Id == id)
        ?? throw new ArgumentException("No se encontró el elemento.", nameof(id));
    private static bool SameConfiguration(FlowNodeDefinition left, FlowNodeDefinition right) =>
        left.Routing.Rule == right.Routing.Rule && left.Routing.Routes.SequenceEqual(right.Routing.Routes) &&
        (left, right) switch
        {
            (SourceNodeDefinition a, SourceNodeDefinition b) => a.Source == b.Source,
            (QueueNodeDefinition a, QueueNodeDefinition b) => a.Queue == b.Queue,
            (ProcessorNodeDefinition a, ProcessorNodeDefinition b) => a.Processor == b.Processor,
            (SinkNodeDefinition, SinkNodeDefinition) => true,
            _ => false
        };
}
