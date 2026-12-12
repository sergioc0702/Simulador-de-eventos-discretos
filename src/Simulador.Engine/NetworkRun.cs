using Simulador.Model;
using Simulador.Model.Expressions;
using Simulador.Engine.Flow;
using Simulador.Engine.Expressions;
using Simulador.Engine.Randomness;
using Simulador.Engine.Recording;
using Simulador.Engine.Statistics;
using System.Runtime.CompilerServices;

namespace Simulador.Engine;

public sealed partial class NetworkRun
{
    private readonly NodeState[] _nodes;
    private readonly Dictionary<string, NodeState> _byId;
    private readonly Queue<NodeState> _ready = new();
    private readonly Queue<NodeState>? _pullReady;
    private bool _hasTransferLogic;
    private readonly TransporterPoolState[] _fleets;
    private readonly OperatorPoolState[] _walkingGroups;
    private readonly ResourceState[] _resources;
    private readonly IReadOnlyDictionary<string, PlantPoint>? _positions;
    private readonly int _maxTransfersAtSameTime;
    private double _lastTransferTime = double.NegativeInfinity;
    private int _transfersAtSameTime;
    private TimeWeightedCount _workInProcess;
    private double _meanCompletedWaitingTime;
    private double _meanCompletedTimeInSystem;
    // Per-type accumulators; most models have one type, so the last one used is cached.
    private readonly SortedDictionary<int, TypeAccumulator> _types = new();
    private TypeAccumulator? _lastType;
    private long _lastEntityId;
    private readonly Dictionary<int, int>? _typePriorities;
    private readonly HashSet<int> _catalogTypes;
    private readonly Dictionary<string, int> _attributeSlots;
    private readonly Dictionary<string, double> _globals;
    private readonly string[] _milestoneNames;
    private readonly long[] _milestoneCounts;
    private readonly double[] _milestoneTotals;
    internal Simulation Calendar { get; }
    /// <summary>The aisles, or null when trips go in a straight line.</summary>
    private PlantPaths? Paths { get; }
    private readonly AisleTraffic? _traffic;
    /// <summary>Master seed: each node derives its own streams from it and its Id.</summary>
    internal int Seed { get; }

    /// <param name="positions">
    /// Centres of the elements in metres; required for transporter groups, walking operators, the elements
    /// they serve and the waypoints, whose aisles they then follow.
    /// </param>
    public NetworkRun(NetworkDefinition definition, int seed = 42, SimulationOptions? options = null, IReadOnlyDictionary<string, PlantPoint>? positions = null, bool inspectEvents = false,
        IReadOnlyList<ProcessFlowDefinition>? processFlows = null)
    {
        ArgumentNullException.ThrowIfNull(definition);
        definition.Validate();
        if (processFlows is { Count: > 0 }) ProcessFlowDefinition.Validate(processFlows, definition);
        Definition = definition;
        _positions = positions;
        Calendar = new Simulation(options, inspectEvents);
        Seed = seed;
        _maxTransfersAtSameTime = (options ?? new SimulationOptions()).MaxTransfersAtSameTime;
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(_maxTransfersAtSameTime);
        _catalogTypes = definition.Types.Select(type => type.Type).ToHashSet();
        _typePriorities = definition.Types.Any(type => type.Priority is not null)
            ? definition.Types.Where(type => type.Priority is not null).ToDictionary(type => type.Type, type => type.Priority!.Value)
            : null;
        _attributeSlots = definition.AttributeNames.Select((name, slot) => (name, slot)).ToDictionary(pair => pair.name, pair => pair.slot, StringComparer.Ordinal);
        _globals = definition.Globals.ToDictionary(global => global.Name, global => global.Value, StringComparer.OrdinalIgnoreCase);
        _milestoneNames = definition.Milestones.Select(milestone => milestone.Name).ToArray();
        _milestoneCounts = new long[_milestoneNames.Length];
        _milestoneTotals = new double[_milestoneNames.Length];
        var waypoints = definition.Nodes.OfType<WaypointNodeDefinition>().ToArray();
        if (waypoints.Length > 0 && positions is not null)
        {
            Paths = new PlantPaths(waypoints, Position);
            if (Paths.HasTrafficRules) _traffic = new(Paths);
        }
        _nodes = definition.Nodes.Select(CreateNode).ToArray();
        _byId = _nodes.ToDictionary(node => node.Id, StringComparer.Ordinal);
        _fleets = _nodes.OfType<TransporterPoolState>().ToArray();
        _walkingGroups = _nodes.OfType<OperatorPoolState>().Where(pool => pool.Walks).ToArray();
        _resources = _nodes.OfType<ResourceState>().ToArray();
        for (var i = 0; i < _resources.Length; i++) _resources[i].Index = i;
        foreach (var node in _nodes)
            switch (node)
            {
                case AcquireState take: take.Resource = (ResourceState)_byId[take.ResourceId]; break;
                case ReleaseState give: give.Resource = (ResourceState)_byId[give.ResourceId]; break;
            }
        foreach (var wait in definition.Nodes.OfType<WaitNodeDefinition>())
        {
            if (wait.Wait.WatchedId is not { } watchedId) continue;
            var (gate, watched) = ((WaitState)_byId[wait.Id], _byId[watchedId]);
            gate.Watched = watched;
            (watched.Watchers ??= []).Add(gate);
        }
        // Each group with the places it travels between: its centre and the elements it serves.
        var served = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        void Serve(string group, string id)
        {
            if (!served.TryGetValue(group, out var places)) served.Add(group, places = [group]);
            places.Add(id);
        }
        for (var i = 0; i < _nodes.Length; i++)
        {
            var node = _nodes[i];
            // A waypoint's routes are aisles, not ways for entities.
            var routing = definition.Nodes[i] is WaypointNodeDefinition ? RoutingDefinition.None : definition.Nodes[i].Routing;
            var targets = routing.Routes.Select(route => _byId[route.TargetId]).ToArray();
            var hasExpressions = routing.Expression is not null || routing.Routes.Any(route => route.ConditionExpression is not null);
            node.Routing = new RoutingState(node.Id, routing, targets, StreamSeed.Derive(seed, node.Id, StreamPurpose.Routing),
                AttributeSlot, hasExpressions ? node.Expressions : null);
            node.ConfigureTriggers(hasExpressions, MilestonesAt(definition.Milestones, node.Id));
            _hasTransferLogic |= node.Triggers is not null;
            node.ConfigurePull();
            if (node.Pull is not null) _pullReady ??= new Queue<NodeState>();
            foreach (var target in targets) target.Incoming.Add(node);
            if (routing.TransporterId is { } fleet)
            {
                node.Transporter = (IEntityTransport)_byId[fleet];
                Serve(fleet, node.Id);
                foreach (var target in targets) Serve(fleet, target.Id);
            }
        }
        foreach (var machine in definition.Nodes.OfType<ProcessorNodeDefinition>())
        {
            if (machine.Processor.Operators is { } use && _byId[use.PoolId] is OperatorPoolState { Walks: true }) Serve(use.PoolId, machine.Id);
            foreach (var stage in machine.Processor.Stages)
                if (stage.Team is { } team && _byId[team.PoolId] is OperatorPoolState { Walks: true }) Serve(team.PoolId, machine.Id);
        }
        foreach (var places in served.Values)
        {
            var points = places.Select(id => (id, Position(id))).ToArray();
            Paths?.CheckJoined(points);
        }
        if (_hasTransferLogic)
            foreach (var node in _nodes) node.Triggers?.StartLifecycle();
        foreach (var rack in _nodes.OfType<StorageState>()) rack.Start();
        foreach (var synchronize in _nodes.OfType<SynchronizeState>()) synchronize.Start();
        foreach (var processor in _nodes.OfType<ProcessorState>()) processor.Start(id => (OperatorPoolState)_byId[id]);
        if (processFlows is { Count: > 0 })
        {
            var flows = processFlows.ToDictionary(flow => flow.Name);
            var resources = _resources.ToDictionary(resource => resource.Id);
            foreach (var flow in processFlows.Where(flow => flow.StartAt.HasValue))
            {
                _startedTokenCount++;
                _ = new ProcessToken(this, flow, flows, resources);
            }
        }
        foreach (var source in _nodes.OfType<SourceState>()) source.Start();
    }

    public long CompletedTokenCount { get; private set; }
    private readonly int _startedTokenCount;
    internal void CompleteToken() => CompletedTokenCount++;

    public RunRecording? Recording { get; private set; }

    public void StartRecording(RecordingLimits? limits = null)
    {
        if (Recording is not null || EventCount != 0 || Now != 0 || IsFaulted)
            throw new InvalidOperationException("Activa el registro antes de iniciar la corrida.");
        Recording = new RunRecording(() => Now, limits ?? new());
        _hasTransferLogic = true;
        foreach (var node in _nodes)
            if (node is ProcessorState processor) processor.RecordActivity(Recording);
    }

    public Func<bool> BindDiagnosticCondition(Expression expression, string? elementId = null)
    {
        ArgumentNullException.ThrowIfNull(expression);
        DiagnosticExpression.ValidateReads(expression, elementId is not null);
        var node = elementId is null ? _nodes.FirstOrDefault() : _byId.GetValueOrDefault(elementId);
        if (node is null) throw new ArgumentException("Elige un elemento de la planta para evaluar la condición.");
        var runtime = new ExpressionRuntime(this, node, observeOutputs: true);
        var bound = runtime.Bind(expression);
        return () => runtime.Evaluate(bound, default, "condición de parada") != 0;
    }

    public CalendarEntry? LastEvent => Calendar.LastEvent;
    public IReadOnlyList<CalendarEntry> NextEvents(int limit = 100) => Calendar.NextEvents(limit);

    public void RecordEvents(bool enabled)
    {
        if (!Calendar.InspectsEvents || Recording is not { } recording)
            throw new InvalidOperationException("Activa la inspección del calendario y el registro de la corrida antes de guardar eventos.");
        Calendar.EventCompleted = enabled ? recording.AddEvent : null;
    }

    public double Now => Calendar.Now;
    public long CreatedCount { get; private set; }
    public long CompletedCount { get; private set; }
    /// <summary>Entities that appeared inside the network by assembling or splitting.</summary>
    public long GeneratedCount { get; private set; }
    /// <summary>Entities absorbed by assembling or splitting.</summary>
    public long ConsumedCount { get; private set; }
    public long WorkInProcess => CreatedCount + GeneratedCount - CompletedCount - ConsumedCount;
    public bool IsFaulted => Calendar.IsFaulted;
    public bool IsStalled => !IsFaulted && PendingEventCount == 0 && (WorkInProcess != 0 || CompletedTokenCount < _startedTokenCount);
    public int PendingEventCount => Calendar.PendingCount;
    public bool Step(CancellationToken cancellationToken = default) => Calendar.Step(cancellationToken);
    public long RunUntil(double horizon, CancellationToken cancellationToken = default) => Calendar.RunUntil(horizon, cancellationToken);
    /// <inheritdoc cref="Simulation.Advance"/>
    public long Advance(double horizon, long maxEvents, CancellationToken cancellationToken = default) => Calendar.Advance(horizon, maxEvents, cancellationToken);
    /// <inheritdoc cref="Simulation.NextEventTime"/>
    public double NextEventTime => Calendar.NextEventTime;
    /// <summary>Events executed so far.</summary>
    public long EventCount => Calendar.ProcessedCount;
    public NodeSnapshot GetNodeSnapshot(string id) => _byId[id].Snapshot();

    public StorageInventory GetStorageInventory(string id) => _byId.GetValueOrDefault(id) is StorageState storage
        ? storage.Inventory() : throw new ArgumentException("Selecciona un almacén de la planta.", nameof(id));
    public NetworkStatistics GetStatistics()
    {
        var throughput = Now == 0 ? 0 : CompletedCount / Now;
        var overflowed = !double.IsFinite(throughput);
        return new NetworkStatistics(Now, WorkInProcess,
            _workInProcess.Maximum, _workInProcess.MeanAt(Now), throughput,
            _meanCompletedWaitingTime, _meanCompletedTimeInSystem, !IsFaulted && !overflowed)
        { ThroughputOverflowed = overflowed };
    }
    public NetworkSnapshot GetSnapshot() => new(Now, CreatedCount, CompletedCount,
        Array.AsReadOnly(_nodes.Select(node => node.Snapshot()).ToArray()), IsStalled)
    {
        Statistics = GetStatistics(), IsFaulted = IsFaulted, Types = GetTypeStatistics(),
        GeneratedCount = GeneratedCount, ConsumedCount = ConsumedCount, Milestones = GetMilestoneStatistics()
    };

    /// <summary>One entry per milestone, in the order of the definition.</summary>
    public IReadOnlyList<MilestoneStatistics> GetMilestoneStatistics()
    {
        if (_milestoneNames.Length == 0) return [];
        var milestones = new MilestoneStatistics[_milestoneNames.Length];
        for (var i = 0; i < milestones.Length; i++)
            milestones[i] = new MilestoneStatistics(_milestoneNames[i], _milestoneCounts[i], _milestoneTotals[i]);
        return Array.AsReadOnly(milestones);
    }

    /// <summary>What moves on the plant now: belt parts, vehicles and machine progress.</summary>
    public PlantMotion GetMotion()
    {
        var belts = new List<BeltMotion>();
        var vehicles = new List<VehicleMotion>();
        var work = new List<WorkMotion>();
        var people = new List<OperatorMotion>();
        var waiting = new List<WaitingMotion>();
        var cargo = new List<CargoMotion>();
        var storage = new List<StorageMotion>();
        foreach (var node in _nodes)
            switch (node)
            {
                case ConveyorState belt: belts.Add(belt.Motion()); break;
                case ConveyorWithPointsState belt: belts.Add(belt.Motion()); break;
                case StorageState rack when rack.Content > 0: storage.Add(rack.Motion()); break;
                case IWaitingLine line when node.Content > 0: waiting.Add(new WaitingMotion(node.Id, line.WaitingTypes(WaitingMotion.MaxShown))); break;
                case ProcessorState machine: work.AddRange(machine.Motion()); break;
                case TransporterPoolState fleet: vehicles.AddRange(fleet.Motion()); cargo.AddRange(fleet.Cargo()); break;
                case OperatorPoolState { Walks: true } pool: people.AddRange(pool.Motion()); break;
            }
        return new PlantMotion(Now, belts.AsReadOnly(), vehicles.AsReadOnly(), work.AsReadOnly()) { Operators = people.AsReadOnly(), Waiting = waiting.AsReadOnly(), Cargo = cargo.AsReadOnly(), Storage = storage.AsReadOnly() };
    }

    /// <summary>One entry per entity type created so far, in ascending type order.</summary>
    public IReadOnlyList<TypeStatistics> GetTypeStatistics() =>
        Array.AsReadOnly(_types.Values.Select(type => type.ToStatistics()).ToArray());

    /// <summary>The slot of an attribute some source gives; see <see cref="FlowEntity.Attributes"/>.</summary>
    internal int AttributeSlot(string name) => _attributeSlots[name];
    /// <summary>Attribute slots plus one hidden slot per milestone, after them, for its start mark.</summary>
    internal int AttributeCount => _attributeSlots.Count + _milestoneNames.Length;
    private int MilestoneSlot(int index) => _attributeSlots.Count + index;

    /// <summary>The milestones that start and end at <paramref name="id"/>, as hidden slots and indexes; null if none.</summary>
    private MilestoneMarks? MilestonesAt(IReadOnlyList<MilestoneDefinition> milestones, string id)
    {
        var starts = new List<int>();
        var ends = new List<int>();
        for (var i = 0; i < milestones.Count; i++)
        {
            if (milestones[i].FromId == id) starts.Add(i);
            if (milestones[i].ToId == id) ends.Add(i);
        }
        return starts.Count == 0 && ends.Count == 0 ? null
            : new MilestoneMarks(starts.Select(MilestoneSlot).ToArray(), ends.Select(index => (MilestoneSlot(index), index)).ToArray());
    }

    /// <summary>
    /// A part reached the end of milestone <paramref name="index"/>, which it started at <paramref name="startedAt"/>.
    /// </summary>
    internal void RecordMilestone(int index, double startedAt)
    {
        _milestoneCounts[index]++;
        _milestoneTotals[index] += Now - startedAt;
    }
    internal NodeState ExpressionNode(string id) => _byId[id];
    internal NetworkDefinition Definition { get; }

    internal double GlobalValue(string name) => _globals[name];
    internal ExpressionRuntime CreateExpressionRuntime(string id) => _byId[id].Expressions;
    internal bool HasCatalogType(int type) => _catalogTypes.Contains(type);

    /// <summary>The priority of the type in the catalog, or <paramref name="otherwise"/>.</summary>
    private int PriorityOf(int type, int otherwise) => _typePriorities is not null && _typePriorities.TryGetValue(type, out var priority) ? priority : otherwise;

    internal FlowEntity CreateEntity(int priority, int type = 1, double[]? attributes = null)
    {
        CreatedCount++;
        var entity = new FlowEntity(++_lastEntityId, Now, PriorityOf(type, priority), type, Attributes: attributes);
        TypeOf(type).CreatedCount++;
        _workInProcess.Set(Now, WorkInProcess);
        return entity;
    }

    /// <summary>
    /// A new entity made from <paramref name="template"/>: same creation time, waiting time, priority and
    /// attributes, without the template's resource units.
    /// </summary>
    internal FlowEntity CreateDerived(in FlowEntity template, int type)
    {
        GeneratedCount++;
        TypeOf(type).CreatedCount++;
        _workInProcess.Set(Now, WorkInProcess);
        return template with { Id = ++_lastEntityId, Type = type, PreferredDestination = -1, Priority = PriorityOf(type, template.Priority), Held = null };
    }

    /// <summary>The entity is absorbed: it gives back its resource units.</summary>
    internal void RecordConsumed(in FlowEntity entity)
    {
        Recording?.Leave(entity.Id);
        ConsumedCount++;
        TypeOf(entity.Type).ConsumedCount++;
        _workInProcess.Set(Now, WorkInProcess);
        GiveBackAll(entity);
    }

    /// <summary>
    /// An assign block changes the type: the entity counts as consumed and one of <paramref name="type"/> as
    /// made, which keeps its creation and waiting time, attributes and resource units.
    /// </summary>
    internal FlowEntity Retype(in FlowEntity entity, int type, bool keepId = false)
    {
        ConsumedCount++;
        TypeOf(entity.Type).ConsumedCount++;
        GeneratedCount++;
        TypeOf(type).CreatedCount++;
        var changed = entity with { Id = keepId ? entity.Id : ++_lastEntityId, Type = type, Priority = PriorityOf(type, entity.Priority) };
        if (!keepId) Recording?.Retype(entity.Id, changed);
        return changed;
    }

    /// <summary>The entity takes <paramref name="units"/> more units of <paramref name="resource"/> (already lent).</summary>
    internal FlowEntity Hold(in FlowEntity entity, ResourceState resource, int units)
    {
        var held = entity.Held is { } current ? (int[])current.Clone() : new int[_resources.Length];
        held[resource.Index] += units;
        return entity with { Held = held };
    }

    /// <summary>The entity gives back every unit of <paramref name="resource"/> it holds.</summary>
    internal FlowEntity GiveBack(in FlowEntity entity, ResourceState resource)
    {
        if (entity.Held is not { } current || current[resource.Index] == 0) return entity;
        resource.Give(current[resource.Index]);
        var held = (int[])current.Clone();
        held[resource.Index] = 0;
        return entity with { Held = held.Any(units => units > 0) ? held : null };
    }

    private void GiveBackAll(in FlowEntity entity)
    {
        if (entity.Held is not { } held) return;
        for (var i = 0; i < held.Length; i++)
            if (held[i] > 0) _resources[i].Give(held[i]);
    }

    internal void RecordExit(FlowEntity entity)
    {
        if (entity.Contents is { } contents)
            foreach (var child in contents) CompleteEntity(child);
        CompleteEntity(entity);
    }

    private void CompleteEntity(in FlowEntity entity)
    {
        Recording?.Complete(entity);
        GiveBackAll(entity);
        CompletedCount++;
        _meanCompletedWaitingTime += (entity.WaitingTime - _meanCompletedWaitingTime) / CompletedCount;
        _meanCompletedTimeInSystem += ((Now - entity.CreatedAt) - _meanCompletedTimeInSystem) / CompletedCount;
        TypeOf(entity.Type).RecordExit(entity.WaitingTime, Now - entity.CreatedAt);
        _workInProcess.Set(Now, WorkInProcess);
    }

    internal double AfterDelay(double delay)
    {
        var time = Now + delay;
        if (!double.IsFinite(time) || (delay > 0 && time <= Now))
            throw new InvalidOperationException($"Delay {delay:R} cannot advance from {Now:R} seconds.");
        return time;
    }

    /// <summary>
    /// For randomly drawn delays: a positive draw too small to advance the clock is rounded to Now.
    /// A constant delay with that property would never advance, so it keeps the stricter check.
    /// </summary>
    internal double AfterSampledDelay(Distribution distribution, ref RandomStream random)
    {
        if (distribution is ConstantDistribution constant) return AfterDelay(constant.Value);
        var time = Now + DistributionSampler.Sample(distribution, ref random);
        if (!double.IsFinite(time))
            throw new InvalidOperationException($"A sampled delay cannot advance from {Now:R} seconds.");
        return time;
    }

    internal void RequestTransfer(NodeState node)
    {
        if (node.QueuedForTransfer) return;
        node.QueuedForTransfer = true;
        _ready.Enqueue(node);
    }

    // Iterative local notifications avoid recursion and whole-graph scans. One callback is atomic.
    internal void DrainTransfers()
    {
        if (_pullReady is null)
        {
            if (_hasTransferLogic) DrainTransfers<WithCustomLogic, WithoutPull>();
            else DrainTransfers<WithoutCustomLogic, WithoutPull>();
        }
        else if (_hasTransferLogic) DrainTransfers<WithCustomLogic, WithPull>();
        else DrainTransfers<WithoutCustomLogic, WithPull>();
    }

    private readonly struct WithCustomLogic;
    private readonly struct WithoutCustomLogic;
    private readonly struct WithPull;
    private readonly struct WithoutPull;

    internal void RequestPull(NodeState destination)
    {
        var pull = destination.Pull!;
        if (pull.Queued || !destination.CanReceive) return;
        pull.Queued = true;
        _pullReady!.Enqueue(destination);
    }

    // Value-type specializations keep both optional paths out of the ordinary transfer loop.
    private void DrainTransfers<TLogic, TPull>() where TLogic : struct where TPull : struct
    {
        Dictionary<NodeState, (FlowEntity Entity, int Route)>? redirected = null;
        while (true)
        {
            if (typeof(TPull) == typeof(WithPull))
            {
                while (_pullReady!.TryDequeue(out var destination)) PullWaiting<TLogic>(destination, ref redirected);
                redirected?.Clear();
            }
            if (!_ready.TryDequeue(out var node)) return;
            node.QueuedForTransfer = false;
            if (node is TransporterPoolState fleet) { fleet.RetryDeliveries(); continue; }
            if (node is OperatorPoolState people) { people.RetryDeliveries(); continue; }
            if (node.PendingTrip is { } trip) { trip.TryLoad(); continue; }
            if (node.Peek() is not { } entity) continue;
            var triggers = typeof(TLogic) == typeof(WithCustomLogic) ? node.Triggers : null;
            if (triggers is not null) entity = triggers.Prepare(entity, node.Routing);
            var selected = node.Routing.Select(entity);
            if (selected < 0)
            {
                node.Refused(node.Routing.RefusedPort(entity));
                node.OnBlocked();
                continue;
            }
            Transfer<TLogic>(node, entity, selected, triggers);
        }
    }

    private void PullWaiting<TLogic>(NodeState destination,
        ref Dictionary<NodeState, (FlowEntity Entity, int Route)>? redirected) where TLogic : struct
    {
        var pull = destination.Pull!;
        pull.Queued = false;
        while (destination.CanReceive)
        {
            var candidates = new List<(NodeState Origin, FlowEntity Entity, int Route, double Score, int Order)>();
            for (var order = 0; order < destination.Incoming.Count; order++)
            {
                var origin = destination.Incoming[order];
                if (!origin.IsBlocked || origin.PendingTrip is not null || origin.Peek() is not { } entity) continue;
                if (redirected is not null && redirected.TryGetValue(origin, out var choice) &&
                    choice.Entity.Id == entity.Id && origin.Routing.Target(choice.Route).Accepts(choice.Entity, hasReservation: true, origin: origin.Id))
                {
                    if (ReferenceEquals(origin.Routing.Target(choice.Route), destination))
                        candidates.Add((origin, choice.Entity, choice.Route, pull.Score(origin, choice.Entity), order));
                    continue;
                }

                if (origin.Triggers is { } triggers) entity = triggers.Prepare(entity, origin.Routing);
                var route = origin.Routing.Select(entity);
                if (route < 0) { origin.Refused(origin.Routing.RefusedPort(entity)); continue; }

                var target = origin.Routing.Target(route);
                if (ReferenceEquals(target, destination))
                    candidates.Add((origin, entity, route, pull.Score(origin, entity), order));
                else if (target.Pull is { Queued: true })
                {
                    // The selected receiver will arbitrate this offer without drawing the route again.
                    (redirected ??= new())[origin] = (entity, route);
                }
                else Transfer<TLogic>(origin, entity, route, origin.Triggers);
            }
            candidates.Sort(static (left, right) =>
            {
                var score = right.Score.CompareTo(left.Score);
                return score != 0 ? score : left.Order.CompareTo(right.Order);
            });
            var moved = false;
            foreach (var item in candidates)
            {
                if (!Transfer<TLogic>(item.Origin, item.Entity, item.Route, item.Origin.Triggers)) continue;
                redirected?.Remove(item.Origin);
                moved = true;
                break;
            }
            if (!moved) return;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool Transfer<TLogic>(NodeState node, in FlowEntity entity, int selected, TriggerRuntime? triggers) where TLogic : struct
    {
        if (!node.MayRelease(entity))
        {
            node.IsBlocked = false;
            return false;
        }

        var destination = node.Routing.Target(selected);
        if (node.Transporter is { } transporter)
        {
            destination.Reserve(entity, node.Id);
            node.Routing.Commit(selected);
            node.IsBlocked = false;
            transporter.Request(node, destination, entity);
            return true;
        }
        if (_lastTransferTime != Now)
        {
            _lastTransferTime = Now;
            _transfersAtSameTime = 0;
        }
        if (_transfersAtSameTime >= _maxTransfersAtSameTime)
            throw new InvalidOperationException($"Exceeded {_maxTransfersAtSameTime} instantaneous transfers at {Now:R} seconds.");
        _transfersAtSameTime++;
        var moving = node.Take();
        if (typeof(TLogic) == typeof(WithCustomLogic))
        {
            Recording?.Leave(moving.Id);
            if (triggers is not null) moving = triggers.Complete(moving);
            destination.Accept(moving, node);
        }
        else destination.AcceptWithoutTriggers(moving, node);
        node.Routing.Commit(selected);
        node.AfterTransfer();
        return true;
    }

    /// <summary>Room may have opened somewhere: vehicles waiting to deliver try again.</summary>
    internal void NotifyDeliveries()
    {
        foreach (var fleet in _fleets)
            if (fleet.HasWaitingDeliveries) RequestTransfer(fleet);
        foreach (var group in _walkingGroups)
            if (group.HasWaitingDeliveries) RequestTransfer(group);
    }

    /// <summary>The way from <paramref name="from"/> to <paramref name="to"/>: by the aisles if there are any.</summary>
    internal PlantRoute Route(PlantSpot from, PlantPoint to) => Paths?.Route(from, to) ?? PlantRoute.Straight(from.Point, to);

    /// <summary>The metres of <see cref="Route"/>, without building it.</summary>
    internal double TravelLength(Traveller traveller, PlantPoint to)
    {
        var from = traveller.StartingSpot(Now);
        var length = Paths?.Length(from, to) ?? from.Point.DistanceTo(to);
        return traveller.IsProtectedAt(Now) ? length + (traveller.ArriveAt - Now) * traveller.Speed : length;
    }

    internal double StartTravel(Traveller traveller, PlantPoint to, bool startIfStationary = true)
    {
        var route = Route(traveller.StartingSpot(Now), to);
        if (route.Length == 0 && !startIfStationary && !traveller.IsProtectedAt(Now)) return 0;
        if (_traffic is { } traffic && (traveller.IsProtectedAt(Now) || Paths!.HasTrafficOn(route)))
            traveller.DepartManaged(route, Now, traffic);
        else traveller.Depart(route, Now, AfterDelay(route.Length / traveller.Speed));
        return route.Length;
    }

    internal PlantPoint Position(string id) => _positions is not null && _positions.TryGetValue(id, out var point)
        ? point : throw new ArgumentException($"'{id}' needs a position on the plant (transporters or walking operators use the distances).");

    private TypeAccumulator TypeOf(int type)
    {
        if (_lastType?.Type == type) return _lastType;
        if (!_types.TryGetValue(type, out var accumulator)) _types.Add(type, accumulator = new TypeAccumulator(type));
        return _lastType = accumulator;
    }

    private sealed class TypeAccumulator(int type)
    {
        private double _meanWaitingTime, _meanTimeInSystem;
        internal int Type => type;
        internal long CreatedCount { get; set; }
        internal long ConsumedCount { get; set; }
        private long CompletedCount { get; set; }

        internal void RecordExit(double waitingTime, double timeInSystem)
        {
            CompletedCount++;
            _meanWaitingTime += (waitingTime - _meanWaitingTime) / CompletedCount;
            _meanTimeInSystem += (timeInSystem - _meanTimeInSystem) / CompletedCount;
        }

        internal TypeStatistics ToStatistics() =>
            new(type, CreatedCount, CompletedCount, CreatedCount - CompletedCount - ConsumedCount, _meanTimeInSystem, _meanWaitingTime)
            { ConsumedCount = ConsumedCount };
    }

    private NodeState CreateNode(FlowNodeDefinition definition) => definition switch
    {
        SourceNodeDefinition source => new SourceState(this, source),
        QueueNodeDefinition queue => new QueueState(this, queue),
        ConveyorNodeDefinition { Conveyor.Checkpoints.IsDefaultOrEmpty: false } conveyor => new ConveyorWithPointsState(this, conveyor),
        ConveyorNodeDefinition conveyor => new ConveyorState(this, conveyor),
        ProcessorNodeDefinition processor => new ProcessorState(this, processor),
        SinkNodeDefinition sink => new SinkState(this, sink),
        OperatorPoolNodeDefinition pool => new OperatorPoolState(this, pool, Position),
        TransporterPoolNodeDefinition fleet => new TransporterPoolState(this, fleet, Position),
        WaypointNodeDefinition waypoint => new WaypointState(this, waypoint),
        StorageNodeDefinition storage => new StorageState(this, storage),
        AssignNodeDefinition assign => new AssignState(this, assign),
        WaitNodeDefinition wait => new WaitState(this, wait),
        ResourceNodeDefinition resource => new ResourceState(this, resource),
        AcquireNodeDefinition acquire => new AcquireState(this, acquire),
        ReleaseNodeDefinition release => new ReleaseState(this, release),
        SynchronizeNodeDefinition synchronize => new SynchronizeState(this, synchronize),
        _ => throw new ArgumentException("Unsupported node definition.")
    };
}
