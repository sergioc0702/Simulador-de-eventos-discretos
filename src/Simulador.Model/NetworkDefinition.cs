using System.Collections.ObjectModel;
using Simulador.Model.Expressions;

namespace Simulador.Model;

/// <summary>Frozen ordered node collection; all node definitions and routes are immutable.</summary>
public sealed class NetworkDefinition
{
    /// <summary>Distinct attribute names a plant may use.</summary>
    public const int MaxAttributes = 32;
    private readonly ReadOnlyCollection<EntityTypeDefinition> _types = Array.AsReadOnly(Array.Empty<EntityTypeDefinition>());
    private readonly ReadOnlyCollection<GlobalValue> _globals = Array.AsReadOnly(Array.Empty<GlobalValue>());
    private readonly ReadOnlyCollection<MilestoneDefinition> _milestones = Array.AsReadOnly(Array.Empty<MilestoneDefinition>());

    private readonly IReadOnlyList<GlobalTable> _tables = Array.Empty<GlobalTable>();
    public IReadOnlyList<GlobalTable> Tables
    {
        get => _tables;
        init
        {
            var copy = value.ToArray();
            if (copy.Any(table => table is null) || copy.Select(table => table.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != copy.Length)
                throw new ArgumentException("Cada tabla debe tener un nombre único.");
            _tables = Array.AsReadOnly(copy);
        }
    }

    public GlobalTable FindTable(string name) => Tables.FirstOrDefault(table =>
        string.Equals(table.Name, name, StringComparison.OrdinalIgnoreCase))
        ?? throw new ArgumentException($"No existe la tabla «{name}».");

    public NetworkDefinition WithTables(IEnumerable<GlobalTable> tables) =>
        new([.. Nodes]) { Types = Types, Globals = Globals, Milestones = Milestones, Tables = tables.ToArray() };

    public ReadOnlyCollection<FlowNodeDefinition> Nodes { get; }
    /// <summary>Names, colours and priorities of entity types; types not listed have none.</summary>
    public IReadOnlyList<EntityTypeDefinition> Types { get => _types; init => _types = Array.AsReadOnly((value ?? []).ToArray()); }
    /// <summary>Named numbers expressions read as <c>parametro.nombre</c>.</summary>
    public IReadOnlyList<GlobalValue> Globals { get => _globals; init => _globals = Array.AsReadOnly((value ?? []).ToArray()); }

    /// <summary>Times measured per part between two elements.</summary>
    public IReadOnlyList<MilestoneDefinition> Milestones { get => _milestones; init => _milestones = Array.AsReadOnly((value ?? []).ToArray()); }

    /// <summary>A copy with other nodes and the same types, values and milestones.</summary>
    public NetworkDefinition WithNodes(IEnumerable<FlowNodeDefinition> nodes) =>
        new(nodes.ToArray()) { Types = Types, Globals = Globals, Milestones = Milestones, Tables = Tables };
    public NetworkDefinition WithTypes(IEnumerable<EntityTypeDefinition> types) =>
        new([.. Nodes]) { Types = types.ToArray(), Globals = Globals, Milestones = Milestones, Tables = Tables };
    public NetworkDefinition WithGlobals(IEnumerable<GlobalValue> globals) =>
        new([.. Nodes]) { Types = Types, Globals = globals.ToArray(), Milestones = Milestones, Tables = Tables };
    public NetworkDefinition WithMilestones(IEnumerable<MilestoneDefinition> milestones) =>
        new([.. Nodes]) { Types = Types, Globals = Globals, Milestones = milestones.ToArray(), Tables = Tables };

    public NetworkDefinition(params FlowNodeDefinition[] nodes)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        Nodes = Array.AsReadOnly((FlowNodeDefinition[])nodes.Clone());
    }

    /// <summary>
    /// Attribute names the sources give or the assign blocks change, in ordinal order: the slots of an
    /// entity's attributes.
    /// </summary>
    public IReadOnlyList<string> AttributeNames => Nodes.OfType<SourceNodeDefinition>()
        .SelectMany(source => source.Source?.Attributes ?? []).Where(attribute => attribute is not null).Select(attribute => attribute.Name)
        .Concat(Nodes.OfType<AssignNodeDefinition>().SelectMany(assign => assign.Assign?.Changes ?? []).Where(change => change is not null)
            .Select(change => change.Name))
        .Concat(Nodes.SelectMany(TriggerDefinition.DeclaredAttributes))
        .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();

    public void Validate() => Validate(openConnections: false);

    /// <summary>Checks an isolated selection whose external flow connections will be made after insertion.</summary>
    public void ValidateCell() => Validate(openConnections: true);

    private void Validate(bool openConnections)
    {
        foreach (var type in _types)
        {
            if (type is null) throw new ArgumentException("Type definitions cannot be null.", nameof(Types));
            type.Validate();
        }
        TypedList.Unique(_types.Select(type => type.Type), nameof(Types));
        if (_types.GroupBy(type => type.Name, StringComparer.OrdinalIgnoreCase).FirstOrDefault(group => group.Count() > 1) is { } named)
            throw new ArgumentException($"Two types are called '{named.Key}'.", nameof(Types));
        var globals = GlobalValue.Validate(_globals);
        var byId = new Dictionary<string, FlowNodeDefinition>(StringComparer.Ordinal);
        foreach (var node in Nodes)
        {
            ArgumentNullException.ThrowIfNull(node);
            if (string.IsNullOrWhiteSpace(node.Id) || !byId.TryAdd(node.Id, node))
                throw new ArgumentException("Node IDs must be nonempty and unique.");
            ArgumentNullException.ThrowIfNull(node.Routing);
            if (node.ValveClosed && node.Profile != FlowProfile.Valve || !(node.Profile switch
            {
                null => true,
                FlowProfile.People or FlowProfile.Water => node is SourceNodeDefinition,
                FlowProfile.Walkway or FlowProfile.Pipe => node is ConveyorNodeDefinition,
                FlowProfile.Tank => node is QueueNodeDefinition { Queue.Capacity: > 0 },
                FlowProfile.Valve => node is ProcessorNodeDefinition
                    { Role: null, Processor: { Capacity: 1, Assembly: null, Split: null, Batch: null, Stages.Count: 0 } },
                _ => false
            })) throw new ArgumentException($"Revisa el perfil de «{node.Id}». El tanque necesita capacidad y la válvula un solo puesto sin transformaciones.");
            ExpressionValidation.ValidateLabels(node);
            node.Cost?.Validate(node);
            switch (node)
            {
                case SourceNodeDefinition source:
                    ArgumentNullException.ThrowIfNull(source.Source);
                    source.Source.Validate();
                    if (source.Source.TableName is { } name) FindTable(name).AsArrivals();
                    break;
                case QueueNodeDefinition queue:
                    ArgumentNullException.ThrowIfNull(queue.Queue);
                    queue.Queue.Validate();
                    break;
                case ProcessorNodeDefinition processor:
                    ArgumentNullException.ThrowIfNull(processor.Processor);
                    processor.Processor.Validate();
                    if (processor.IsHandlingStation && (processor.Processor.Capacity != 1 || processor.Processor.Stages.Count != 2
                        || processor.Processor.Batch != null || processor.Processor.Assembly != null || processor.Processor.Split != null))
                        throw new ArgumentException($"«{processor.Id}» requiere un puesto, dos etapas adicionales y una pieza por ciclo.");
                    break;
                case StorageNodeDefinition storage:
                    ArgumentNullException.ThrowIfNull(storage.Storage);
                    storage.Storage.Validate();
                    break;
                case ConveyorNodeDefinition conveyor:
                    ArgumentNullException.ThrowIfNull(conveyor.Conveyor);
                    conveyor.Conveyor.Validate();
                    break;
                case SinkNodeDefinition or WaypointNodeDefinition:
                    break;
                case OperatorPoolNodeDefinition pool:
                    ArgumentNullException.ThrowIfNull(pool.Pool);
                    pool.Pool.Validate();
                    break;
                case TransporterPoolNodeDefinition fleet:
                    ArgumentNullException.ThrowIfNull(fleet.Fleet);
                    fleet.Fleet.Validate();
                    break;
                case AssignNodeDefinition assign:
                    ArgumentNullException.ThrowIfNull(assign.Assign);
                    assign.Assign.Validate();
                    break;
                case WaitNodeDefinition wait:
                    ArgumentNullException.ThrowIfNull(wait.Wait);
                    wait.Wait.Validate();
                    break;
                case ResourceNodeDefinition resource:
                    ArgumentNullException.ThrowIfNull(resource.Resource);
                    resource.Resource.Validate();
                    break;
                case AcquireNodeDefinition acquire:
                    ArgumentNullException.ThrowIfNull(acquire.Acquire);
                    acquire.Acquire.Validate();
                    break;
                case ReleaseNodeDefinition release:
                    ArgumentNullException.ThrowIfNull(release.Release);
                    break;
                case SynchronizeNodeDefinition synchronize:
                    ArgumentNullException.ThrowIfNull(synchronize.Synchronize);
                    break;
                default:
                    throw new ArgumentException("Unsupported node definition.");
            }
        }

        MilestoneDefinition.Validate(_milestones, byId);
        var attributes = new HashSet<string>(AttributeNames, StringComparer.Ordinal);
        if (attributes.Count > MaxAttributes)
            throw new ArgumentException($"A plant uses at most {MaxAttributes} different attributes.");
        foreach (var node in Nodes)
        {
            node.Triggers?.Validate(node, byId, attributes, globals, Tables);
            var routing = node.Routing;
            if (!Enum.IsDefined(routing.Rule)) throw new ArgumentOutOfRangeException(nameof(routing.Rule));
            ValidateRoutingStrategy(node);
            if (routing.Rule == RoutingRule.ByOutput)
            {
                if (node is not ProcessorNodeDefinition { Processor.Split: { } split } ||
                    !split.UnpackContainer && (split.OutputType is not null || split.Count < 2))
                    throw new ArgumentException($"«{node.Id}» necesita desempacar o conservar el original y generar copias para separar salidas.");
                if (routing.Routes.Count > 2 || !openConnections && routing.Routes.Count != 2)
                    throw new ArgumentException($"Conecta dos destinos en «{node.Id}». Primero las piezas o copias y después la caja o el original.");
            }
            if (node is QueueNodeDefinition { Queue.Discipline: QueueDiscipline.Attribute } queue && !attributes.Contains(queue.Queue.SortAttribute!))
                throw new ArgumentException($"La cola {queue.Id} necesita un atributo definido en una fuente.");
            if (node is ProcessorNodeDefinition { Processor.TimeAttribute: { } timeAttribute } timed)
                RequireAttribute(timeAttribute, attributes, $"the machine '{timed.Id}'");
            if (!openConnections && node is ProcessorNodeDefinition { Processor.Assembly: { } recipe })
                foreach (var part in recipe.Parts)
                    if (part.Origin is { } from && (!byId.TryGetValue(from, out var origin) || !origin.Routing.Routes.Any(r => r.TargetId == node.Id)))
                        throw new ArgumentException($"Conecta «{from}» a «{node.Id}» o corrige el origen en la receta.");
            if (node is ProcessorNodeDefinition staged)
                foreach (var stage in staged.Processor.Stages)
                    if (stage.Team is { } team) ValidateOperators(staged, team, byId);
            if (node is ProcessorNodeDefinition { Processor.Operators: { } use } machine) ValidateOperators(machine, use, byId);
            ValidateLogic(node, byId, attributes, openConnections);
            if (node is WaypointNodeDefinition)
            {
                ValidateAisles(node, byId);
                continue;
            }
            if (node is SinkNodeDefinition or OperatorPoolNodeDefinition or TransporterPoolNodeDefinition or ResourceNodeDefinition)
            {
                if (routing.Routes.Count != 0 || routing.TransporterId is not null)
                    throw new ArgumentException($"Quita los destinos de «{node.Id}». Las salidas, grupos y recursos no envían piezas.");
                continue;
            }
            if (routing.TransporterId is { } fleetId && (!byId.TryGetValue(fleetId, out var fleetNode) ||
                !CanCarry(fleetNode)))
                throw new ArgumentException($"«{node.Id}» necesita un grupo de vehículos o de operarios con velocidad al caminar.");
            if ((routing.Routes.Count == 0 && !openConnections) || (routing.Rule == RoutingRule.Fixed && routing.Routes.Count > 1))
                throw new ArgumentException(routing.Routes.Count == 0
                    ? $"Conecta «{node.Id}» a un destino antes de ejecutar."
                    : $"«{node.Id}» tiene varios destinos. Conserva solo uno o cambia la regla de envío fijo.");
            var destinations = new HashSet<string>(StringComparer.Ordinal);
            var weightSum = 0d;
            foreach (var route in routing.Routes)
            {
                ArgumentNullException.ThrowIfNull(route);
                if (route.TargetId is null || !byId.TryGetValue(route.TargetId, out var target))
                    throw new ArgumentException($"El destino «{route.TargetId}» de «{node.Id}» no existe. Vuelve a conectar la salida.");
                if (target is SourceNodeDefinition || target.Id == node.Id || !destinations.Add(target.Id))
                    throw new ArgumentException($"Revisa la conexión de «{node.Id}» a «{target.Id}». Elige otro destino que no sea una entrada ni esté ya conectado.");
                if (target is OperatorPoolNodeDefinition or TransporterPoolNodeDefinition or ResourceNodeDefinition)
                    throw new ArgumentException($"«{target.Id}» es un grupo o recurso. Quita la conexión desde «{node.Id}» y asígnalo en las propiedades del objeto.");
                if (target is WaypointNodeDefinition)
                    throw new ArgumentException($"«{target.Id}» es un punto de paso. Conecta «{node.Id}» a un objeto que reciba piezas.");
                if (routing.Rule == RoutingRule.ShortestQueue && target is not QueueNodeDefinition)
                    throw new ArgumentException($"En «{node.Id}», la regla de cola más corta solo admite colas. Cambia el destino «{target.Id}» o la regla.");
                if (!double.IsFinite(route.Weight) || route.Weight < 0)
                    throw new ArgumentOutOfRangeException(nameof(route.Weight));
                weightSum += route.Weight;
            }
            if (routing.Routes.Count > 0 && (!double.IsFinite(weightSum) || weightSum <= 0))
            {
                if (routing.Rule is RoutingRule.Weighted or RoutingRule.RandomAvailable)
                    throw new ArgumentException($"Revisa las salidas de «{node.Id}». Asigna al menos un peso positivo y comprueba que la suma sea finita.");
            }
            ValidateTypes(node.Id, routing);
            ValidateConditions(node.Id, routing, attributes);
            ValidateRouteExpressions(node, byId, attributes, globals);
            ValidateProcessExpressions(node, byId, attributes, globals);
        }
    }

    public void ValidateNodeExpressions(FlowNodeDefinition replacement)
    {
        if (replacement is SourceNodeDefinition { Source.TableName: { } name }) FindTable(name).AsArrivals();
        ValidateRoutingStrategy(replacement);
        replacement.Cost?.Validate(replacement);
        if (replacement.Triggers is null && !HasProcessExpressions(replacement) &&
            replacement.Routing.Expression is null && replacement.Pull is not { Requirement: not null } and not { Value: not null } &&
            !replacement.Routing.Routes.Any(route => route.ConditionExpression is not null)) return;
        var edited = WithNodes(Nodes.Select(node => node.Id == replacement.Id ? replacement : node));
        var nodes = edited.Nodes.ToDictionary(node => node.Id, StringComparer.Ordinal);
        var attributes = edited.AttributeNames.ToHashSet(StringComparer.Ordinal);
        var globals = GlobalNames;
        replacement.Triggers?.Validate(replacement, nodes, attributes, globals, Tables);
        ValidateRouteExpressions(replacement, nodes, attributes, globals);
        ValidateProcessExpressions(replacement, nodes, attributes, globals);
    }

    /// <summary>Checks <paramref name="milestones"/> against these nodes only, so an unfinished plant can still edit them.</summary>
    public void ValidateMilestones(IReadOnlyList<MilestoneDefinition> milestones) =>
        MilestoneDefinition.Validate(milestones, Nodes.Where(node => node is not null).GroupBy(node => node.Id, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal));

    /// <summary>The names of <see cref="Globals"/>, ignoring case.</summary>
    public IReadOnlySet<string> GlobalNames => _globals.Select(global => global.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static bool HasProcessExpressions(FlowNodeDefinition node) => node is ProcessorNodeDefinition machine &&
        (machine.Processor.Stages.Any(s => s.OnStart != null || s.OnFinish != null) || machine.Processor.ProcessingTime is ExpressionDistribution ||
            machine.Processor.TimesByType?.Any(time => time.Time is ExpressionDistribution) == true);

    private void ValidateProcessExpressions(FlowNodeDefinition node,
        IReadOnlyDictionary<string, FlowNodeDefinition> nodes, IReadOnlySet<string> attributes, IReadOnlySet<string> globals)
    {
        if (node is not ProcessorNodeDefinition machine) return;
        foreach (var stage in machine.Processor.Stages)
            stage.Actions?.Validate(machine, nodes, attributes, globals, Tables);
        if (machine.Processor.ProcessingTime is ExpressionDistribution expression) ValidateText(expression.Text, "Tiempo de proceso");
        foreach (var time in machine.Processor.TimesByType ?? [])
            if (time.Time is ExpressionDistribution typed) ValidateText(typed.Text, $"Tiempo del tipo {time.Type}");

        void ValidateText(string text, string label)
        {
            try { ExpressionValidation.Validate(ExpressionParser.Parse(text), node, nodes, attributes, globals, Tables); }
            catch (Exception error) when (error is ArgumentException or ExpressionException)
            {
                throw new ArgumentException($"«{node.Id}», {label}: {error.Message}", error);
            }
        }
    }

    private void ValidateRouteExpressions(FlowNodeDefinition node,
        IReadOnlyDictionary<string, FlowNodeDefinition> nodes, IReadOnlySet<string> attributes, IReadOnlySet<string> globals)
    {
        ValidateText(node.Routing.Expression, $"Número de conexión de '{node.Id}'");
        if (node.Pull is { } pull)
        {
            ValidateText(pull.Requirement, $"Solo jalar si de '{node.Id}'");
            ValidateText(pull.Value, $"Valor para jalar de '{node.Id}'");
        }
        foreach (var route in node.Routing.Routes)
        {
            if (route.ConditionExpression is not { } expression) continue;
            try
            {
                if (route.Condition is not null) throw new ArgumentException("Usa una sola condición por conexión.");
                ExpressionValidation.Validate(ExpressionParser.Parse(expression.Text), node, nodes, attributes, globals, Tables);
            }
            catch (Exception error) when (error is ArgumentException or ExpressionException)
            {
                throw new ArgumentException($"Condición de la conexión a {route.TargetId}: {error.Message}", error);
            }
        }

        void ValidateText(ExpressionDefinition? expression, string label)
        {
            if (expression is null) return;
            try { ExpressionValidation.Validate(ExpressionParser.Parse(expression.Text), node, nodes, attributes, globals, Tables); }
            catch (Exception error) when (error is ArgumentException or ExpressionException)
            {
                throw new ArgumentException($"{label} («{expression.Text}»): {error.Message}", error);
            }
        }
    }

    private static void ValidateRoutingStrategy(FlowNodeDefinition node)
    {
        var routing = node.Routing;
        if (node is not WaypointNodeDefinition && routing.Routes.Any(route => route is { OneWay: true } or { Exclusive: true }))
            throw new ArgumentException($"«{node.Id}»: configura el sentido único y la exclusión en un tramo entre puntos de paso.");
        if (routing.Rule == RoutingRule.ByExpression && string.IsNullOrWhiteSpace(routing.Expression?.Text))
            throw new ArgumentException($"Número de conexión de '{node.Id}': escribe una expresión.");
        if (routing.Rule != RoutingRule.ByExpression && routing.Expression is not null)
            throw new ArgumentException($"La expresión de envío de '{node.Id}' se usa con «Según expresión».");
        if (node.Pull is not { } pull) return;
        if (node is not (QueueNodeDefinition or ProcessorNodeDefinition or StorageNodeDefinition or ConveyorNodeDefinition))
            throw new ArgumentException($"'{node.Id}' no puede jalar piezas. Usa una cola, máquina, almacén o cinta.");
        if (!Enum.IsDefined(pull.Rule))
            throw new ArgumentException($"Elige una regla válida para jalar piezas en '{node.Id}'.");
        if (pull.Rule == PullRule.ByExpression && string.IsNullOrWhiteSpace(pull.Value?.Text))
            throw new ArgumentException($"Valor para jalar de '{node.Id}': escribe una expresión.");
        if (pull.Rule != PullRule.ByExpression && pull.Value is not null)
            throw new ArgumentException($"El valor para jalar de '{node.Id}' se usa con «Mayor valor de una expresión».");
    }

    private static void ValidateConditions(string nodeId, RoutingDefinition routing, HashSet<string> attributes)
    {
        if (routing.Rule != RoutingRule.ByAttribute)
        {
            if (routing.Routes.Any(route => route.HasCondition))
                throw new ArgumentException($"Routes from '{nodeId}' only carry a condition with by-attribute routing.");
            return;
        }
        foreach (var condition in routing.Routes.Select(route => route.Condition).OfType<AttributeCondition>())
        {
            condition.Validate();
            RequireAttribute(condition.Attribute, attributes, $"the routes of '{nodeId}'");
        }
        if (routing.Routes.Count(route => !route.HasCondition) > 1)
            throw new ArgumentException($"By-attribute routing from '{nodeId}' allows only one route without a condition.");
    }

    /// <summary>An attribute is read somewhere: some source must give it, so a misspelt name is caught.</summary>
    private static void RequireAttribute(string name, HashSet<string> attributes, string user)
    {
        AttributeAssignment.ValidName(name);
        if (!attributes.Contains(name))
            throw new ArgumentException($"The attribute '{name}' used by {user} is not given by any source or assign block.");
    }

    /// <summary>Elements whose content a wait block may watch: those that hold parts.</summary>
    public static bool CanCarry(FlowNodeDefinition node) =>
        node is TransporterPoolNodeDefinition or OperatorPoolNodeDefinition { Pool.WalkSpeed: not null };

    public static bool HoldsParts(FlowNodeDefinition node) =>
        node is not (SinkNodeDefinition or OperatorPoolNodeDefinition or TransporterPoolNodeDefinition or WaypointNodeDefinition or ResourceNodeDefinition);

    private void ValidateLogic(FlowNodeDefinition node, Dictionary<string, FlowNodeDefinition> byId, HashSet<string> attributes, bool openConnections)
    {
        ResourceDefinition Resource(string? id, string block) =>
            id is not null && byId.TryGetValue(id, out var target) && target is ResourceNodeDefinition resource
                ? resource.Resource
                : throw new ArgumentException($"The block '{block}' uses a resource that does not exist: '{id}'.");
        switch (node)
        {
            case WaitNodeDefinition { Wait: var wait }:
                if (wait.Rule == WaitRule.Batch)
                {
                    if (wait.WatchedId is not null) throw new ArgumentException($"The wait block '{node.Id}' groups parts and watches no element.");
                    break;
                }
                if (wait.WatchedId is null || !byId.TryGetValue(wait.WatchedId, out var watched))
                    throw new ArgumentException($"The wait block '{node.Id}' watches an element that does not exist: '{wait.WatchedId}'.");
                if (watched.Id == node.Id || !HoldsParts(watched))
                    throw new ArgumentException($"The wait block '{node.Id}' must watch another element that holds parts, not '{watched.Id}'.");
                break;
            case AcquireNodeDefinition { Acquire: var acquire }:
                var units = Resource(acquire.ResourceId, node.Id).Count;
                if (acquire.Units < 1 || acquire.Units > units)
                    throw new ArgumentOutOfRangeException(nameof(acquire.Units), acquire.Units,
                        $"The block '{node.Id}' must take between 1 and {units} units of '{acquire.ResourceId}'.");
                if (node.Routing.TransporterId is not null)
                    throw new ArgumentException($"The block '{node.Id}' takes resources and cannot send with transporters: put a queue after it.");
                break;
            case ReleaseNodeDefinition { Release: var release }:
                Resource(release.ResourceId, node.Id);
                break;
            case SynchronizeNodeDefinition { Synchronize: var synchronize }:
                var inputs = Nodes.Count(other => other is not WaypointNodeDefinition && other.Routing.Routes.Any(route => route?.TargetId == node.Id));
                if (!openConnections && inputs < 2) throw new ArgumentException($"The synchronize block '{node.Id}' needs at least two inputs.");
                if (synchronize.MatchAttribute is { } match) RequireAttribute(match, attributes, $"the synchronize block '{node.Id}'");
                break;
        }
    }

    /// <summary>A waypoint's routes are aisles to other waypoints, each once.</summary>
    private static void ValidateAisles(FlowNodeDefinition waypoint, Dictionary<string, FlowNodeDefinition> byId)
    {
        if (waypoint.Routing.TransporterId is not null) throw new ArgumentException($"The waypoint '{waypoint.Id}' cannot use transporters.");
        var joined = new HashSet<string>(StringComparer.Ordinal);
        foreach (var route in waypoint.Routing.Routes)
        {
            ArgumentNullException.ThrowIfNull(route);
            if (route.TargetId is null || !byId.TryGetValue(route.TargetId, out var target) || target is not WaypointNodeDefinition)
                throw new ArgumentException($"The aisles of '{waypoint.Id}' must join other waypoints.");
            if (route.Condition is not null) throw new ArgumentException($"The aisles of '{waypoint.Id}' cannot carry conditions.");
            if (target.Id == waypoint.Id || !joined.Add(target.Id))
                throw new ArgumentException($"The waypoint '{waypoint.Id}' has an aisle to itself or a repeated one.");
            CheckAisleRules(waypoint.Id, route, target);
        }
    }

    public void ValidateAisleRules(WaypointNodeDefinition waypoint)
    {
        foreach (var route in waypoint.Routing.Routes)
        {
            if (!route.OneWay && !route.Exclusive) continue;
            if (Nodes.FirstOrDefault(node => node.Id == route.TargetId) is not WaypointNodeDefinition target)
                throw new ArgumentException($"«{route.TargetId}» debe ser un punto de paso de la planta.");
            CheckAisleRules(waypoint.Id, route, target);
        }
    }

    private static void CheckAisleRules(string origin, RouteDefinition route, FlowNodeDefinition target)
    {
        if ((route.OneWay || route.Exclusive) && target.Routing.Routes.Any(reverse => reverse?.TargetId == origin))
            throw new ArgumentException($"El tramo «{origin}» a «{target.Id}» está duplicado. Quita el tramo inverso para configurar el sentido o la exclusión.");
    }

    private static void ValidateOperators(ProcessorNodeDefinition machine, OperatorUse use, Dictionary<string, FlowNodeDefinition> byId)
    {
        if (use.PoolId is null || !byId.TryGetValue(use.PoolId, out var target) || target is not OperatorPoolNodeDefinition pool)
            throw new ArgumentException($"Machine '{machine.Id}' uses an operator group that does not exist.");
        if (use.Count < 1 || use.Count > pool.Pool.Count)
            throw new ArgumentOutOfRangeException(nameof(use.Count), use.Count,
                $"Machine '{machine.Id}' must ask for between 1 and {pool.Pool.Count} operators of '{pool.Id}'.");
        if (!Enum.IsDefined(use.Mode)) throw new ArgumentOutOfRangeException(nameof(use.Mode));
        if (use.Mode == OperatorMode.Setup && machine.Processor.Setup is null)
            throw new ArgumentException($"Machine '{machine.Id}' uses operators only for setup but never prepares.");
    }

    private static void ValidateTypes(string nodeId, RoutingDefinition routing)
    {
        if (routing.Rule != RoutingRule.ByType)
        {
            if (routing.Routes.Any(route => route.Type is not null))
                throw new ArgumentException($"Routes from '{nodeId}' only carry a type with by-type routing.");
            return;
        }
        var typed = routing.Routes.Where(route => route.Type is not null).Select(route => route.Type!.Value).ToArray();
        foreach (var type in typed) TypedList.ValidType(type, nameof(RouteDefinition.Type));
        TypedList.Unique(typed, nameof(RouteDefinition.Type));
        if (routing.Routes.Count - typed.Length > 1)
            throw new ArgumentException($"By-type routing from '{nodeId}' allows only one route for every other type.");
    }
}
