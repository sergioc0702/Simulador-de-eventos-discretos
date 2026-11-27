using Simulador.Model;
using Simulador.Engine.Flow;
using Simulador.Engine.Statistics;

namespace Simulador.Engine;

public sealed class NetworkRun
{
    private readonly NodeState[] _nodes;
    private readonly Dictionary<string, NodeState> _byId;
    private readonly Queue<NodeState> _ready = new();
    private readonly int _maxTransfersAtSameTime;
    private double _lastTransferTime = double.NegativeInfinity;
    private int _transfersAtSameTime;
    private TimeWeightedCount _workInProcess;
    private double _meanCompletedWaitingTime;
    private double _meanCompletedTimeInSystem;
    internal Simulation Calendar { get; }

    public NetworkRun(NetworkDefinition definition, int seed = 42, SimulationOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(definition);
        definition.Validate();
        Calendar = new Simulation(options);
        _maxTransfersAtSameTime = (options ?? new SimulationOptions()).MaxTransfersAtSameTime;
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(_maxTransfersAtSameTime);
        _nodes = definition.Nodes.Select(CreateNode).ToArray();
        _byId = _nodes.ToDictionary(node => node.Id, StringComparer.Ordinal);
        for (var i = 0; i < _nodes.Length; i++)
        {
            var node = _nodes[i];
            var routing = definition.Nodes[i].Routing;
            var targets = routing.Routes.Select(route => _byId[route.TargetId]).ToArray();
            node.Routing = new RoutingState(routing, targets, unchecked(seed * 397 ^ i));
            foreach (var target in targets) target.Incoming.Add(node);
        }
        foreach (var source in _nodes.OfType<SourceState>()) source.Start();
    }

    public double Now => Calendar.Now;
    public long CreatedCount { get; private set; }
    public long CompletedCount { get; private set; }
    public bool IsFaulted => Calendar.IsFaulted;
    public bool IsStalled => !IsFaulted && PendingEventCount == 0 && CreatedCount != CompletedCount;
    public int PendingEventCount => Calendar.PendingCount;
    public bool Step(CancellationToken cancellationToken = default) => Calendar.Step(cancellationToken);
    public long RunUntil(double horizon, CancellationToken cancellationToken = default) => Calendar.RunUntil(horizon, cancellationToken);
    public NodeSnapshot GetNodeSnapshot(string id) => _byId[id].Snapshot();
    public NetworkStatistics GetStatistics()
    {
        var throughput = Now == 0 ? 0 : CompletedCount / Now;
        var overflowed = !double.IsFinite(throughput);
        return new NetworkStatistics(Now, CreatedCount - CompletedCount,
            _workInProcess.Maximum, _workInProcess.MeanAt(Now), throughput,
            _meanCompletedWaitingTime, _meanCompletedTimeInSystem, !IsFaulted && !overflowed)
        { ThroughputOverflowed = overflowed };
    }
    public NetworkSnapshot GetSnapshot() => new(Now, CreatedCount, CompletedCount,
        Array.AsReadOnly(_nodes.Select(node => node.Snapshot()).ToArray()), IsStalled)
    { Statistics = GetStatistics(), IsFaulted = IsFaulted };

    internal FlowEntity CreateEntity(int priority)
    {
        var entity = new FlowEntity(++CreatedCount, Now, priority);
        _workInProcess.Set(Now, CreatedCount - CompletedCount);
        return entity;
    }

    internal void RecordExit(FlowEntity entity)
    {
        CompletedCount++;
        _meanCompletedWaitingTime += (entity.WaitingTime - _meanCompletedWaitingTime) / CompletedCount;
        _meanCompletedTimeInSystem += ((Now - entity.CreatedAt) - _meanCompletedTimeInSystem) / CompletedCount;
        _workInProcess.Set(Now, CreatedCount - CompletedCount);
    }

    internal double AfterDelay(double delay)
    {
        var time = Now + delay;
        if (!double.IsFinite(time) || (delay > 0 && time <= Now))
            throw new InvalidOperationException($"Delay {delay:R} cannot advance from {Now:R} seconds.");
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
        while (_ready.TryDequeue(out var node))
        {
            node.QueuedForTransfer = false;
            if (node.Peek() is not { } entity) continue;
            var selected = node.Routing.Select(entity);
            if (selected < 0)
            {
                node.IsBlocked = true;
                continue;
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
            node.Routing.Target(selected).Accept(moving);
            node.Routing.Commit(selected);
            node.AfterTransfer();
        }
    }

    private NodeState CreateNode(FlowNodeDefinition definition) => definition switch
    {
        SourceNodeDefinition source => new SourceState(this, source),
        QueueNodeDefinition queue => new QueueState(this, queue),
        ProcessorNodeDefinition processor => new ProcessorState(this, processor),
        SinkNodeDefinition sink => new SinkState(this, sink),
        _ => throw new ArgumentException("Unsupported node definition.")
    };
}
