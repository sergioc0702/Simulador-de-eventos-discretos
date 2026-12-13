using Simulador.Model;

namespace Simulador.Application.Editing;

public sealed partial class EditorDocument
{
    private readonly EditorHistory _history;
    public EditorDocument(SimulationProject project, int historyCapacity = 100)
    {
        ArgumentNullException.ThrowIfNull(project);
        project.Validate();
        _history = new EditorHistory(historyCapacity);
        Current = project with { Layout = PlantGeometry.CompleteLayout(project) };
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

    public string AddNode(FlowNodeKind kind, NodePosition position, MachinePreset preset = MachinePreset.Simple)
    {
        position.Validate();
        if (preset != MachinePreset.Simple && MachineCatalog.Kind(preset) != kind)
            throw new ArgumentException("El perfil no corresponde al objeto.", nameof(preset));
        var prefix = preset != MachinePreset.Simple ? MachineCatalog.Describe(preset).Prefix : kind switch
        {
            FlowNodeKind.Source => "entrada", FlowNodeKind.Queue => "cola", FlowNodeKind.Processor => MachineCatalog.Describe(preset).Prefix,
            FlowNodeKind.Sink => "salida", FlowNodeKind.Operators => "operarios",
            FlowNodeKind.Conveyor => "cinta", FlowNodeKind.Transporters => "transporte", FlowNodeKind.Waypoint => "paso", FlowNodeKind.Storage => "almacen",
            FlowNodeKind.Assign => "asignar", FlowNodeKind.Wait => "esperar", FlowNodeKind.Acquire => "tomar", FlowNodeKind.Release => "soltar",
            FlowNodeKind.Synchronize => "sincronizar", FlowNodeKind.Resource => "recurso", _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        // Take and release blocks start with the first resource of the plant, if there is one.
        var resource = Current.Network.Nodes.OfType<ResourceNodeDefinition>().FirstOrDefault()?.Id ?? "";
        var ids = Current.Network.Nodes.Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        var number = 1;
        while (ids.Contains($"{prefix}_{number}")) number++;
        var id = $"{prefix}_{number}";
        FlowNodeDefinition node = preset switch
        {
            MachinePreset.People or MachinePreset.Water => new SourceNodeDefinition(id, new(0, 1, 4), RoutingDefinition.None),
            MachinePreset.Walkway => new ConveyorNodeDefinition(id, new(10, 1.25, 0.8), RoutingDefinition.None),
            MachinePreset.Pipe => new ConveyorNodeDefinition(id, new(6, 1, 1), RoutingDefinition.None),
            MachinePreset.Tank => new QueueNodeDefinition(id, new(10), RoutingDefinition.None),
            MachinePreset.Valve => new ProcessorNodeDefinition(id, new(2), RoutingDefinition.None),
            _ => kind switch
            {
                FlowNodeKind.Source => new SourceNodeDefinition(id, new SourceDefinition(0, 10, 4), RoutingDefinition.None),
                FlowNodeKind.Queue => new QueueNodeDefinition(id, new QueueDefinition(), RoutingDefinition.None),
                FlowNodeKind.Processor => MachineCatalog.Create(id, preset),
                FlowNodeKind.Operators => new OperatorPoolNodeDefinition(id, new OperatorPoolDefinition(1)),
                FlowNodeKind.Conveyor => new ConveyorNodeDefinition(id, new ConveyorDefinition(10, 1, 1), RoutingDefinition.None),
                FlowNodeKind.Transporters => new TransporterPoolNodeDefinition(id, new TransporterPoolDefinition(1, 1)),
                FlowNodeKind.Waypoint => new WaypointNodeDefinition(id, RoutingDefinition.None),
                FlowNodeKind.Storage => new StorageNodeDefinition(id, new StorageDefinition(4, 3), RoutingDefinition.None),
                FlowNodeKind.Assign => new AssignNodeDefinition(id, new AssignDefinition(), RoutingDefinition.None),
                FlowNodeKind.Wait => new WaitNodeDefinition(id, new WaitDefinition(WaitRule.UntilBelow, 5), RoutingDefinition.None),
                FlowNodeKind.Acquire => new AcquireNodeDefinition(id, new AcquireDefinition(resource), RoutingDefinition.None),
                FlowNodeKind.Release => new ReleaseNodeDefinition(id, new ReleaseDefinition(resource), RoutingDefinition.None),
                FlowNodeKind.Synchronize => new SynchronizeNodeDefinition(id, new SynchronizeDefinition(), RoutingDefinition.None),
                FlowNodeKind.Resource => new ResourceNodeDefinition(id, new ResourceDefinition(1)),
                _ => new SinkNodeDefinition(id)
            }
        };
        if (Enum.TryParse<FlowProfile>(preset.ToString(), out var profile))
            node = node with { Profile = profile };
        Current = _history.Execute(Current, new NodeChange([new(null, node, Current.Network.Nodes.Count, AfterPosition: position)]));
        return id;
    }

    public void MoveNode(string id, NodePosition position)
    {
        GetNode(id);
        position.Validate();
        if (Current.Layout!.Positions[id] == position) return;
        Current = _history.Execute(Current, new MoveChange([new(id, Current.Layout.Positions[id], position)]));
    }

    public void Connect(string sourceId, string targetId)
    {
        var source = GetNode(sourceId);
        var target = GetNode(targetId);
        if (source is OperatorPoolNodeDefinition || target is OperatorPoolNodeDefinition)
            throw new ArgumentException("Los operarios no reciben piezas: asígnalos desde la máquina con «Necesita operario».");
        if (source is TransporterPoolNodeDefinition || target is TransporterPoolNodeDefinition)
            throw new ArgumentException("Los transportadores no reciben piezas: márcalos en el elemento que envía con «Usar transportador».");
        if (source is ResourceNodeDefinition || target is ResourceNodeDefinition)
            throw new ArgumentException("Los recursos no reciben piezas: elígelos en un bloque «Tomar recurso».");
        if (source is WaypointNodeDefinition || target is WaypointNodeDefinition)
        {
            if (source is not WaypointNodeDefinition || target is not WaypointNodeDefinition || sourceId == targetId)
                throw new ArgumentException("Los puntos de paso solo se unen con otros puntos de paso: cada unión es un tramo de pasillo.");
            if (source.Routing.Routes.Any(route => route.TargetId == targetId) || target.Routing.Routes.Any(route => route.TargetId == sourceId))
                throw new ArgumentException("Ese tramo de pasillo ya existe. Ajusta su sentido y exclusión desde el inspector del punto de origen.");
            ReplaceNode(source with { Routing = source.Routing.With(source.Routing.Rule, [.. source.Routing.Routes, new RouteDefinition(targetId)]) });
            return;
        }
        if (sourceId == targetId || source is SinkNodeDefinition || target is SourceNodeDefinition)
            throw new ArgumentException("Conecta una salida de origen con una entrada compatible, sin unir el nodo consigo mismo.");
        if (source.Routing.Routes.Any(route => route.TargetId == targetId)) throw new ArgumentException("La conexión ya existe.");
        if (source.Routing.Rule == RoutingRule.ShortestQueue && target is not QueueNodeDefinition)
            throw new ArgumentException("La regla de cola más corta necesita una cola como destino.");
        if (source.Routing.Rule == RoutingRule.ByOutput && source.Routing.Routes.Count >= 2)
            throw new ArgumentException("La separación ya tiene dos destinos. Quita una conexión o cambia la regla.");
        var rule = source.Routing.Rule == RoutingRule.Fixed && source.Routing.Routes.Count > 0 ? RoutingRule.RoundRobin : source.Routing.Rule;
        var routes = source.Routing.Routes.ToList();
        var next = new RouteDefinition(targetId);
        if (source is ProcessorNodeDefinition { Role: StationRole.Inspection } && rule == RoutingRule.Weighted)
            next = next with { Weight = routes.Count switch { 0 => 90, 1 => 7, _ => 3 } };
        if (source is ProcessorNodeDefinition { Role: StationRole.Sorting } && rule == RoutingRule.ByType)
        {
            var fallback = routes.FindIndex(r => r.Type is null);
            if (fallback >= 0)
            {
                var type = 1;
                while (routes.Any(r => r.Type == type)) type++;
                routes[fallback] = routes[fallback] with { Type = type };
            }
        }
        routes.Add(next);
        ReplaceNode(source with { Routing = source.Routing.With(rule, routes) });
    }

    public void RemoveNode(string id)
    {
        RemoveNodes([id]);
    }

    public void ReplaceNode(FlowNodeDefinition replacement)
    {
        ArgumentNullException.ThrowIfNull(replacement);
        var original = GetNode(replacement.Id);
        if (original.GetType() != replacement.GetType()) throw new ArgumentException("El tipo de elemento no puede cambiar.");
        if (SameConfiguration(original, replacement)) return;
        if (replacement is ResourceNodeDefinition resized) CheckTokenResource(resized.Id, resized.Resource.Count);
        if (original is OperatorPoolNodeDefinition { Pool.WalkSpeed: not null } &&
            replacement is OperatorPoolNodeDefinition { Pool.WalkSpeed: null } &&
            Current.Network.Nodes.FirstOrDefault(node => node.Routing.TransporterId == replacement.Id) is { } origin)
            throw new ArgumentException($"«{origin.Id}» usa este grupo para transportar piezas. Cambia su grupo de transporte antes de quitar la velocidad.");
        if (original is ProcessorNodeDefinition { Processor.Breakdowns: not null } &&
            replacement is ProcessorNodeDefinition { Processor.Breakdowns: null } &&
            Current.Run.Calendar?.Failures.FirstOrDefault(profile => profile.FromMachine == replacement.Id) is { } profile)
            throw new ArgumentException($"«{profile.Name}» usa estas averías. Cambia la máquina de referencia del calendario antes de quitarlas.");
        if (replacement is ConveyorNodeDefinition belt) belt.Conveyor.ValidateCheckpoints();
        if (replacement is WaypointNodeDefinition waypoint) Current.Network.ValidateAisleRules(waypoint);
        Simulador.Model.Expressions.ExpressionValidation.ValidateLabels(replacement);
        Current.Network.ValidateNodeExpressions(replacement);
        if (original is ProcessorNodeDefinition machine && replacement is ProcessorNodeDefinition updated
            && machine.Processor.Operators != updated.Processor.Operators)
            ValidateVariantOperatorRequests(replacement);
        foreach (var parameter in Current.Parameters)
        {
            if (!parameter.Controls(replacement.Id)) continue;
            _ = parameter.Read(replacement);
            foreach (var variant in Current.Variants)
                if (variant.Values.TryGetValue(parameter.Name, out var value))
                    parameter.ValidateValue(replacement, value);
        }
        Current = _history.Execute(Current, new NodeChange([new(original, replacement, Current.Network.Nodes.IndexOf(original))]));
    }

    public void SetProject(string name, RunSettings settings)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        settings.Validate();
        settings.Calendar?.ValidateMachines(Current.Network);
        if (Current.Name != name || Current.Run != settings)
            Current = _history.Execute(Current, new SettingsChange(Current.Name, Current.Run, name, settings));
    }
    /// <summary>Replaces the product type catalog (names, colours and priorities) as one undoable change.</summary>
    public void SetTypes(IReadOnlyList<EntityTypeDefinition> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        new NetworkDefinition { Types = types }.Validate();
        if (!Current.Network.Types.SequenceEqual(types))
            Current = _history.Execute(Current, new TypesChange([.. Current.Network.Types], [.. types]));
    }
    public void MarkSaved(SimulationProject snapshot)
    {
        if (ReferenceEquals(snapshot, Current)) _history.MarkSaved();
    }
    public IEnumerable<string> ElementsWithoutDestination() =>
        Current.Network.Nodes.Where(node => node is not (SinkNodeDefinition or OperatorPoolNodeDefinition or TransporterPoolNodeDefinition
            or WaypointNodeDefinition or ResourceNodeDefinition) && node.Routing.Routes.Count == 0).Select(node => node.Id);

    public IReadOnlyList<string> Validate()
    {
        var errors = ElementsWithoutDestination().Select(id => $"{id}: conecta al menos un destino.").ToList();
        var pools = Current.Network.Nodes.OfType<OperatorPoolNodeDefinition>().ToDictionary(pool => pool.Id, StringComparer.Ordinal);
        foreach (var machine in Current.Network.Nodes.OfType<ProcessorNodeDefinition>())
        {
            if (machine.Processor.Operators is not { } use) continue;
            if (!pools.TryGetValue(use.PoolId, out var pool)) errors.Add($"{machine.Id}: el grupo de operarios «{use.PoolId}» no existe.");
            else if (use.Count > pool.Pool.Count)
                errors.Add($"{machine.Id}: pide {use.Count} operarios y «{pool.Id}» solo tiene {pool.Pool.Count}.");
            if (use.Mode == OperatorMode.Setup && machine.Processor.Setup is null)
                errors.Add($"{machine.Id}: usa operario solo para preparar, pero no tiene preparación.");
        }
        var fleets = Current.Network.Nodes.Where(NetworkDefinition.CanCarry).Select(group => group.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var node in Current.Network.Nodes)
            if (node.Routing.TransporterId is { } fleet && !fleets.Contains(fleet))
                errors.Add($"{node.Id}: elige un grupo de transporte válido. «{fleet}» debe ser un grupo de vehículos o de operarios que caminen.");
        errors.AddRange(LogicErrors());
        var attributes = Current.Network.AttributeNames.ToHashSet(StringComparer.Ordinal);
        foreach (var node in Current.Network.Nodes)
        {
            var used = node switch
            {
                ProcessorNodeDefinition { Processor.TimeAttribute: { } timed } => [timed],
                SynchronizeNodeDefinition { Synchronize.MatchAttribute: { } match } => [match],
                _ => new List<string>()
            };
            if (node.Routing.Rule == RoutingRule.ByAttribute)
            {
                used.AddRange(node.Routing.Routes.Select(route => route.Condition?.Attribute).OfType<string>());
                if (node.Routing.Routes.Count(route => !route.HasCondition) > 1)
                    errors.Add($"{node.Id}: según atributo, solo una conexión puede quedar sin condición («en otro caso»).");
            }
            errors.AddRange(used.Distinct(StringComparer.Ordinal).Where(name => !attributes.Contains(name))
                .Select(name => $"{node.Id}: ninguna entrada ni bloque Asignar fija el atributo «{name}»."));
        }
        if (errors.Count == 0)
        {
            try { Current.Validate(); }
            catch (ArgumentException error) { errors.Add(error.Message); }
        }
        if (errors.Count == 0 && PlantGeometry.Unjoined(Current) is { } cut)
            errors.Add($"{cut.Element}: no hay pasillo hasta «{cut.Group}»; une con tramos los puntos de paso más cercanos a los dos.");
        return errors;
    }
    /// <summary>What the logic blocks miss: the element a wait block watches, the resource of take and release, two inputs to synchronize.</summary>
    private IEnumerable<string> LogicErrors()
    {
        var byId = Current.Network.Nodes.ToDictionary(node => node.Id, StringComparer.Ordinal);
        string? ResourceError(string id, string resourceId, string missing)
        {
            if (resourceId.Length == 0) return $"{id}: {missing}";
            if (!byId.TryGetValue(resourceId, out var target)) return $"{id}: el recurso «{resourceId}» no existe.";
            return target is ResourceNodeDefinition ? null : $"{id}: «{resourceId}» no es un recurso.";
        }
        foreach (var node in Current.Network.Nodes)
            switch (node)
            {
                case WaitNodeDefinition { Wait: { Rule: WaitRule.UntilBelow } wait }:
                    if (string.IsNullOrEmpty(wait.WatchedId)) yield return $"{node.Id}: elige qué elemento vigila.";
                    else if (!byId.TryGetValue(wait.WatchedId, out var watched)) yield return $"{node.Id}: el elemento vigilado «{wait.WatchedId}» no existe.";
                    else if (watched.Id == node.Id) yield return $"{node.Id}: no puede vigilarse a sí mismo; elige otro elemento.";
                    else if (!NetworkDefinition.HoldsParts(watched))
                        yield return $"{node.Id}: «{watched.Id}» no guarda piezas; vigila una cola, una máquina u otro elemento que las tenga.";
                    break;
                case AcquireNodeDefinition { Acquire: var acquire }:
                    if (ResourceError(node.Id, acquire.ResourceId, "elige el recurso del que toma unidades.") is { } error) yield return error;
                    else if (byId[acquire.ResourceId] is ResourceNodeDefinition { Resource.Count: var count } && acquire.Units > count)
                        yield return $"{node.Id}: toma {acquire.Units} unidades y «{acquire.ResourceId}» solo tiene {count}.";
                    if (node.Routing.TransporterId is not null)
                        yield return $"{node.Id}: un bloque que toma recursos no envía con transportador; pon una cola después.";
                    break;
                case ReleaseNodeDefinition { Release: var release }:
                    if (ResourceError(node.Id, release.ResourceId, "elige el recurso que devuelve.") is { } missing) yield return missing;
                    break;
                case SynchronizeNodeDefinition:
                    if (Current.Network.Nodes.Count(other => other is not WaypointNodeDefinition && other.Routing.Routes.Any(route => route.TargetId == node.Id)) < 2)
                        yield return $"{node.Id}: necesita al menos dos entradas; une otra conexión a él.";
                    break;
            }
    }

    private FlowNodeDefinition GetNode(string id) => Current.Network.Nodes.FirstOrDefault(node => node.Id == id)
        ?? throw new ArgumentException("No se encontró el elemento.", nameof(id));
    private static bool SameConfiguration(FlowNodeDefinition left, FlowNodeDefinition right) =>
        left.Profile == right.Profile && left.ValveClosed == right.ValveClosed && left.TimeUnit == right.TimeUnit &&
        left.Routing.Rule == right.Routing.Rule && left.Routing.Routes.SequenceEqual(right.Routing.Routes) &&
        left.Routing.TransporterId == right.Routing.TransporterId && left.Routing.Expression == right.Routing.Expression &&
        left.Pull == right.Pull && left.Cost == right.Cost && left.Labels.SequenceEqual(right.Labels) &&
        (left.Triggers?.Enter ?? []).SequenceEqual(right.Triggers?.Enter ?? []) &&
        (left.Triggers?.BeforeExit ?? []).SequenceEqual(right.Triggers?.BeforeExit ?? []) &&
        (left.Triggers?.Lifecycle ?? []).SequenceEqual(right.Triggers?.Lifecycle ?? []) &&
        left.Triggers?.Timer == right.Triggers?.Timer && left.Triggers?.ReceiveInto == right.Triggers?.ReceiveInto &&
        (left, right) switch
        {
            (SourceNodeDefinition a, SourceNodeDefinition b) => a.Source == b.Source,
            (QueueNodeDefinition a, QueueNodeDefinition b) => a.Queue == b.Queue,
            (ProcessorNodeDefinition a, ProcessorNodeDefinition b) => a.Role == b.Role && a.Processor == b.Processor,
            (SinkNodeDefinition, SinkNodeDefinition) => true,
            (OperatorPoolNodeDefinition a, OperatorPoolNodeDefinition b) => a.Pool == b.Pool,
            (ConveyorNodeDefinition a, ConveyorNodeDefinition b) => a.Conveyor == b.Conveyor,
            (TransporterPoolNodeDefinition a, TransporterPoolNodeDefinition b) => a.Fleet == b.Fleet,
            (WaypointNodeDefinition, WaypointNodeDefinition) => true,
            (StorageNodeDefinition a, StorageNodeDefinition b) => a.Storage == b.Storage,
            (AssignNodeDefinition a, AssignNodeDefinition b) => a.Assign == b.Assign,
            (WaitNodeDefinition a, WaitNodeDefinition b) => a.Wait == b.Wait,
            (AcquireNodeDefinition a, AcquireNodeDefinition b) => a.Acquire == b.Acquire,
            (ReleaseNodeDefinition a, ReleaseNodeDefinition b) => a.Release == b.Release,
            (SynchronizeNodeDefinition a, SynchronizeNodeDefinition b) => a.Synchronize == b.Synchronize,
            (ResourceNodeDefinition a, ResourceNodeDefinition b) => a.Resource == b.Resource,
            _ => false
        };
}
