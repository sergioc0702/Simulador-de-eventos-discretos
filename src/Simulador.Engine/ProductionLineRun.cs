using Simulador.Model;

namespace Simulador.Engine;

/// <summary>
/// Run-local state for a fixed production line with an unbounded FIFO queue and one server.
/// Shares the calendar's single-owner, exclusive-horizon and fail-stop contracts.
/// </summary>
public sealed class ProductionLineRun
{
    private const int CompletionPriority = -1;
    private readonly ProductionLineDefinition _definition;
    private readonly Simulation _simulation;
    private readonly Queue<Entity> _waiting = new();
    private readonly Action<Simulation> _arrival;
    private readonly Action<Simulation> _completion;
    private ActiveJob? _current;
    private long _createdCount;
    private long _completedCount;
    private long? _lastCompletedEntityId;
    private double _meanCompletedWaitingTime;
    private double _meanCompletedTimeInSystem;
    private double _completedBusyTime;

    public ProductionLineRun(ProductionLineDefinition definition, SimulationOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(definition);
        definition.Validate();
        _definition = definition;
        _simulation = new Simulation(options);
        _arrival = OnArrival;
        _completion = OnCompletion;
        if (definition.Source.Count > 0)
            _simulation.Schedule(definition.Source.FirstArrivalTime, _arrival);
    }

    public double Now => _simulation.Now;
    public int PendingEventCount => _simulation.PendingCount;
    public bool IsFaulted => _simulation.IsFaulted;
    public bool Step(CancellationToken cancellationToken = default) => _simulation.Step(cancellationToken);
    public long RunUntil(double horizon, CancellationToken cancellationToken = default) =>
        _simulation.RunUntil(horizon, cancellationToken);

    /// <summary>
    /// Waiting and time-in-system means include completed entities only. Busy time includes
    /// partial service at the current clock; utilization is measured from t=0, including idle time.
    /// </summary>
    public ProductionLineSnapshot GetSnapshot()
    {
        var busyTime = _completedBusyTime + (_current is { } job ? Now - job.StartedAt : 0);
        return new ProductionLineSnapshot(
            Now, _createdCount, _completedCount, _waiting.Count, _current.HasValue ? 1 : 0,
            _current?.Entity.Id, _lastCompletedEntityId,
            _meanCompletedWaitingTime, _meanCompletedTimeInSystem,
            busyTime, Now == 0 ? 0 : busyTime / Now);
    }

    private void OnArrival(Simulation simulation)
    {
        var entity = new Entity(++_createdCount, simulation.Now);
        if (_current is null) StartProcessing(entity);
        else _waiting.Enqueue(entity);

        // Generate lazily: never enqueue the entire source schedule up front.
        if (_createdCount < _definition.Source.Count)
            simulation.Schedule(AddDelay(_definition.Source.ArrivalInterval), _arrival);
    }

    private void StartProcessing(Entity entity)
    {
        // Keep ownership even if scheduling fails, so diagnostics preserve entity conservation.
        _current = new ActiveJob(entity, Now);
        _simulation.Schedule(AddDelay(_definition.Processor.ProcessingTime), _completion, CompletionPriority);
    }

    private void OnCompletion(Simulation simulation)
    {
        var job = _current ?? throw new InvalidOperationException("Completion without an active job.");
        _completedCount++;
        _lastCompletedEntityId = job.Entity.Id;
        // Running means avoid overflow in a sum of individually finite durations.
        var wait = job.StartedAt - job.Entity.CreatedAt;
        var timeInSystem = simulation.Now - job.Entity.CreatedAt;
        _meanCompletedWaitingTime += (wait - _meanCompletedWaitingTime) / _completedCount;
        _meanCompletedTimeInSystem += (timeInSystem - _meanCompletedTimeInSystem) / _completedCount;
        _completedBusyTime += simulation.Now - job.StartedAt;
        _current = null;
        if (_waiting.TryDequeue(out var next)) StartProcessing(next);
    }

    private double AddDelay(double delay)
    {
        var time = Now + delay;
        if (!double.IsFinite(time) || (delay > 0 && time <= Now))
            throw new InvalidOperationException(
                $"Delay {delay:R} cannot produce a finite advancing time from {Now:R} seconds.");
        return time;
    }

    private readonly record struct Entity(long Id, double CreatedAt);
    private readonly record struct ActiveJob(Entity Entity, double StartedAt);
}
