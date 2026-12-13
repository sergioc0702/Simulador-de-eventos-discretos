using Simulador.Engine.Randomness;
using Simulador.Model;
using Simulador.Engine.Recording;
using Simulador.Engine.Expressions;
using Simulador.Model.Expressions;
using Simulador.Engine.Statistics;

namespace Simulador.Engine.Flow;

/// <summary>
/// A machine with one or more places. With one place it processes one batch at a time (a batch of one
/// without a batch definition; an assembly collects its recipe; a split takes one entity and releases
/// several). With several, each entity takes the first free place and is worked on there with its own
/// time; they leave in the order they finish. Phases of a place: collecting → setting up → processing →
/// releasing → empty. "Working" covers setup and processing: a failure, or the end of a shift that
/// pauses, freezes both and they go on afterwards with what was left. Off shift the machine takes no
/// entities and starts no work. With one place the states (collecting, setting up, processing, blocked,
/// idle and down) are exclusive, so their times add up to the observed time; busy and setup times are
/// per place, so utilization is the busy fraction of all places.
/// </summary>
internal sealed partial class ProcessorState : NodeState
{
    /// <summary>A place of the machine: the entities it works on together and its stretch of work.</summary>
    private sealed class Station : IOperatorClient
    {
        private readonly ProcessorState _machine;

        internal Station(ProcessorState machine, int size)
        {
            _machine = machine;
            Items = new FlowEntity[size];
            Completion = _ => machine.OnCompletion(this);
        }

        // In arrival order; a linear buffer that resets when it empties.
        internal FlowEntity[] Items;
        internal readonly Action<Simulation> Completion;
        internal int Head, Count;
        internal int StageIndex; // zero is the base process
        internal bool Working; // setting up or processing, or waiting for the operators to do so
        internal bool SettingUp, SetupPending, Releasing;
        internal OperatorPoolState? TeamPool;
        public string TaskName => SetupPending ? "Preparación" : StageIndex == 0 ? "Proceso" : _machine._stages[StageIndex - 1].Name;
        public int StagePriority => StageIndex == 0 ? _machine._operatorUse?.Priority ?? 0 : _machine._stages[StageIndex - 1].Priority;
        internal bool HoldingOperators;
        internal bool WaitingOperators; // also kept through a stop, to ask again afterwards
        internal double StartedAt;      // start of the current stretch of work
        internal double CompletionAt;
        internal double WorkDuration;   // length of the current preparation or processing, for its progress
        internal double RemainingWork;  // what was left when the machine stopped
        internal bool IsFree => Count == 0 && !Working && !Releasing;

        public string Id => _machine.Id;
        public bool OperatorsOnTheWay { get; set; }
        public void OnOperatorsGranted() => _machine.OnOperatorsGranted(this);
    }

    // Shift changes go before anything else at the same instant: a work period is [start, end). A pausing
    // shift freezes the work after everything else at its end, so work due then still finishes.
    private const int ShiftPriority = -2, FreezePriority = 1;

    private readonly Distribution _processingTime;
    private readonly IReadOnlyList<ProcessingStage> _stages;
    private bool _usesTimeExpressions;
    private BoundExpression? _processingExpression;
    private Dictionary<int, BoundExpression>? _timeExpressionsByType;
    private readonly double? _constantTime;
    private RandomStream _service;
    // Slot of the attribute that multiplies the processing time, or −1.
    private readonly int _timeSlot;
    private readonly Dictionary<int, Distribution>? _timesByType;
    private readonly Station[] _stations;
    private readonly Queue<Station> _finished = new(); // places whose work is done, in the order it finished
    private int _content;
    private int _free; // empty places, with several
    private double _busyTime; // place-seconds
    private StateDuration _idle = new(initiallyActive: true);

    private readonly int _batchSize; // entities a single place takes per cycle
    private readonly double? _maxWait;
    private readonly Action<Simulation> _batchDeadline;
    private double _deadlineAt;
    private StateDuration _collecting;
    private long _batchCount, _processedCount;

    private readonly BreakdownDefinition? _breakdowns;
    private RandomStream _failures;
    private RandomStream _repairs;
    private readonly Action<Simulation> _failure;
    private readonly Action<Simulation> _repair;
    private StateDuration _down;
    private long _failureCount;

    private readonly SetupDefinition? _setup;
    private RandomStream _setups;
    private double _setupTime;
    private long _setupCount;
    private int _lastType; // 0 = none yet; entity types start at 1

    // Assembly: recipe types, counts and what the current cycle still lacks.
    private readonly int _outputType;
    private readonly bool _keepParts;
    private readonly IReadOnlyList<PartCount>? _recipe;
    private readonly int[]? _partCounts;
    private readonly int[]? _missing;
    private readonly int[]? _reservedParts;
    // Split: entities released per entity received; the type of new entities (0 = copies).
    private readonly int _splitCount;
    private readonly int _splitType;

    // Operators: borrowed by a place before the stretch of work that needs them, returned at its end.
    private readonly OperatorUse? _operatorUse;
    private OperatorPoolState? _pool;
    private OperatorPoolState?[]? _stagePools;
    private TriggerRuntime?[]? _stageActions;
    private int _waitingStations;
    private StateDuration _operatorWait;

    // Shifts: the work periods within the cycle (touching ones joined) and where the calendar is.
    private readonly ShiftDefinition? _shifts;
    private readonly WorkPeriod[] _periods = [];
    private readonly Action<Simulation> _shiftStart;
    private readonly Action<Simulation> _shiftEnd;
    private readonly Action<Simulation> _freeze;
    private StateDuration _offShift;
    private bool _paused; // frozen by a pausing shift
    private long _cycle;
    private int _period; // the current work period, or the next one while off shift

    internal ProcessorState(NetworkRun run, ProcessorNodeDefinition definition) : base(run, definition, FlowNodeKind.Processor)
    {
        _processingTime = definition.Processor.ProcessingTime;
        _stages = definition.Processor.Stages;
        _timeSlot = definition.Processor.TimeAttribute is { } attribute ? run.AttributeSlot(attribute) : -1;
        // Constant times skip the distribution dispatch on the hot path.
        _constantTime = (_processingTime as ConstantDistribution)?.Value;
        _timesByType = definition.Processor.TimesByType?.ToDictionary(time => time.Type, time => time.Time);
        _service = new RandomStream(StreamSeed.Derive(run.Seed, definition.Id, StreamPurpose.Service));
        _operatorUse = definition.Processor.Operators;
        _maxWait = definition.Processor.Batch?.MaxWait;
        var buffer = _batchSize = definition.Processor.Batch?.Size ?? 1;
        if (definition.Processor.Assembly is { } assembly)
        {
            _outputType = assembly.OutputType;
            _pack = assembly.PackIntoContainer;
            _recipe = assembly.Parts;
            _keepParts = assembly.KeepParts;
            _partCounts = assembly.Parts.Select(part => part.Count).ToArray();
            _missing = (int[])_partCounts.Clone();
            _reservedParts = new int[_partCounts.Length];
            buffer = _batchSize = assembly.TotalParts;
        }
        if (definition.Processor.Split is { } split)
        {
            _unpackLimit = split.UnpackLimit;
            _reverse = split.ReverseOrder;
            _unpack = split.UnpackContainer;
            _splitCount = _unpack ? 0 : split.Count;
            _splitType = split.OutputType ?? 0;
            buffer = split.Count;
        }
        var places = definition.Processor.Capacity;
        _closedValve = definition.ValveClosed;
        _stations = places == 1 ? [new Station(this, buffer)] : Enumerable.Range(0, places).Select(_ => new Station(this, 1)).ToArray();
        _free = places;
        ChoosesRouteOnRelease = _missing is not null || _splitType != 0 || _unpack;
        _batchDeadline = OnBatchDeadline;
        _breakdowns = definition.Processor.Breakdowns;
        _failures = new RandomStream(StreamSeed.Derive(run.Seed, definition.Id, StreamPurpose.Failure));
        _repairs = new RandomStream(StreamSeed.Derive(run.Seed, definition.Id, StreamPurpose.Repair));
        _failure = OnFailure;
        _repair = OnRepair;
        _setup = definition.Processor.Setup;
        _setups = new RandomStream(StreamSeed.Derive(run.Seed, definition.Id, StreamPurpose.Setup));
        _shifts = definition.Processor.Shifts;
        _shiftStart = OnShiftStart;
        _shiftEnd = OnShiftEnd;
        _freeze = OnFreeze;
        if (_shifts is not null)
        {
            var periods = new List<WorkPeriod>();
            foreach (var period in _shifts.Periods)
                if (periods.Count > 0 && periods[^1].End == period.Start) periods[^1] = periods[^1] with { End = period.End };
                else periods.Add(period);
            _periods = periods.ToArray();
        }
    }

    private bool IsDown => _down.IsActive;
    private bool OffShift => _offShift.IsActive;
    /// <summary>Work under way is frozen: in repair, or off shift when the shift pauses.</summary>
    private bool Stopped => IsDown || _paused;
    /// <summary>Takes entities and starts work.</summary>
    private readonly bool _closedValve;
    private bool Open => !_closedValve && !IsDown && !OffShift;
    private Station Single => _stations[0];
    private bool IsCollecting => _stations.Length == 1 && Single.Count > 0 && !Single.Working && !Single.Releasing;
    internal override int Content => _content;
    internal override bool CanReceive => _stations.Length == 1
        ? !Single.Working && !Single.Releasing && Single.Count + Reserved < _batchSize && Open
        : _free > Reserved && Open;

    internal override bool Accepts(in FlowEntity entity, bool hasReservation, string? origin)
    {
        if (!base.Accepts(entity, hasReservation)) return false;
        if (_unpack && entity.Contents is null)
            throw new InvalidOperationException($"«{Id}» requiere un contenedor lleno. Conecta la salida de una máquina que empaca.");
        if ((_missing is not null || _splitCount > 0) && entity.Contents is not null)
            throw new InvalidOperationException($"«{Id}» recibió un contenedor lleno. Desempácalo antes de transformarlo.");
        if (_missing is null) return true;
        var part = PartIndex(entity.Type, origin);
        return _missing[part] - _reservedParts![part] > 0;
    }

    // Assembly: a part on its way counts against what the recipe still needs of its type.
    internal override void Reserve(in FlowEntity entity, string? origin)
    {
        base.Reserve(entity);
        if (_missing is not null) _reservedParts![PartIndex(entity.Type, origin)]++;
    }

    internal override void Unreserve(in FlowEntity entity, string? origin)
    {
        base.Unreserve(entity);
        if (_missing is not null) _reservedParts![PartIndex(entity.Type, origin)]--;
    }

    private int PartIndex(int type, string? origin)
    {
        for (var i = 0; i < _recipe!.Count; i++)
            if (_recipe[i].Type == type && (_recipe[i].Origin is null || _recipe[i].Origin == origin)) return i;
        throw new InvalidOperationException(
            $"La entidad de tipo {type} llegó a '{Id}', que ensambla otros tipos: la receta no incluye el tipo {type}.");
    }

    internal override FlowEntity? Peek()
    {
        if (Stopped || !_finished.TryPeek(out var place)) return null;
        var entity = place.Items[place.Head];
        if (!Routing.SeparatesOutputs) return entity;
        var original = _unpack ? place.Count == 1 : place.Head == 0;
        return entity with { PreferredDestination = original ? 1 : 0 };
    }

    internal void Start(Func<string, OperatorPoolState> pools)
    {
        if (_processingTime is ExpressionDistribution expression) _processingExpression = BindTime(expression);
        if (_timesByType is not null)
            foreach (var (type, time) in _timesByType)
                if (time is ExpressionDistribution typed)
                    (_timeExpressionsByType ??= []).Add(type, BindTime(typed));
        _usesTimeExpressions = _processingExpression is not null || _timeExpressionsByType is not null;
        if (_operatorUse is not null) _pool = pools(_operatorUse.PoolId);
        if (_stages.Count > 0)
            _stagePools = _stages.Select(s => s.Team is { } team ? pools(team.PoolId) : null).ToArray();
        if (_stages.Any(s => s.OnStart is not null || s.OnFinish is not null))
            _stageActions = _stages.Select(s => s.Actions is { } a ? new TriggerRuntime(a, Expressions, Run, this, false) : null).ToArray();
        if (_breakdowns is not null) ScheduleNextFailure();
        if (_shifts is null) return;
        if (_periods.Length == 0)
        {
            _offShift.Set(Run.Now, true);
            UpdateIdle(Run.Now);
            return;
        }
        if (_periods[0].Start > 0)
        {
            _offShift.Set(Run.Now, true);
            UpdateIdle(Run.Now);
            ScheduleEvent(_periods[0].Start, _shiftStart, CalendarEventKind.ShiftStart, ShiftPriority);
        }
        else ScheduleShiftEnd();
    }

    protected override void Store(FlowEntity entity) => Store(entity, null);

    protected override void Store(FlowEntity entity, NodeState? from)
    {
        var now = Run.Now;
        var place = _stations.Length == 1 ? Single : FreePlace();
        place.Items[place.Count++] = entity;
        _content++;
        if (_stations.Length > 1) _free--;
        if (_missing is not null) _missing[PartIndex(entity.Type, from?.Id)]--;
        if (place.Count == 1 && _batchSize > 1)
        {
            _collecting.Set(now, true);
            if (_maxWait is { } wait)
            {
                _deadlineAt = Run.AfterDelay(wait);
                ScheduleEvent(_deadlineAt, _batchDeadline, CalendarEventKind.BatchDeadline);
            }
        }
        UpdateIdle(now);
        if (place.Count == _batchSize) StartBatch(place, now);
    }

    private Station FreePlace()
    {
        foreach (var place in _stations)
            if (place.IsFree) return place;
        throw new InvalidOperationException($"'{Id}' received an entity without a free place.");
    }

    private void OnBatchDeadline(Simulation _)
    {
        // Stale deadlines of earlier batches fall before the current one and are ignored.
        if (IsCollecting && Open && Run.Now >= _deadlineAt) StartBatch(Single, Run.Now);
    }

    private void StartBatch(Station place, double now)
    {
        _collecting.Set(now, false);
        place.Working = true;
        place.StageIndex = 0;
        var type = WorkType(place);
        place.SetupPending = false;
        if (_setup is not null)
        {
            place.SetupPending = _setup.Mode == SetupMode.Always || (_lastType != 0 && _lastType != type);
            _lastType = type;
        }
        BeginStretch(place, now);
    }

    // Starts the pending setup or processing of a place, first borrowing the operators it needs.
    private void BeginStretch(Station place, double now)
    {
        var stage = place.StageIndex == 0 ? null : _stages[place.StageIndex - 1];
        var group = stage?.Team is not null ? _stagePools![place.StageIndex - 1]
            : stage?.Automatic != true && _pool is not null && NeedsOperators(place.SetupPending) ? _pool : null;
        if (group is not null && !place.HoldingOperators)
        {
            place.TeamPool = group;
            if (!group.TryAcquire(place, (stage?.Team ?? _operatorUse!).Count))
            {
                place.WaitingOperators = true;
                _waitingStations++;
                _operatorWait.Set(now, true);
                RecordActivityIfEnabled();
                return;
            }
            place.HoldingOperators = true;
        }
        if (place.SetupPending) StartSetup(place, now);
        else StartProcessing(place, WorkType(place), now);
    }

    private bool NeedsOperators(bool setup) => _operatorUse!.Mode switch
    {
        OperatorMode.Setup => setup,
        OperatorMode.Processing => !setup,
        _ => true
    };

    private void OnOperatorsGranted(Station place)
    {
        var now = Run.Now;
        place.WaitingOperators = false;
        _waitingStations--;
        _operatorWait.Set(now, _waitingStations > 0);
        place.HoldingOperators = true;
        if (place.SetupPending) StartSetup(place, now);
        else StartProcessing(place, WorkType(place), now);
    }

    private void ReleaseOperators(Station place)
    {
        place.HoldingOperators = false;
        place.TeamPool!.Release(place);
    }

    private void StartSetup(Station place, double now)
    {
        place.SettingUp = true;
        place.StartedAt = now;
        _setupCount++;
        place.CompletionAt = Run.AfterSampledDelay(_setup!.Time, ref _setups);
        place.WorkDuration = place.CompletionAt - now;
        ScheduleEvent(place.CompletionAt, place.Completion, CalendarEventKind.SetupComplete, -1);
        RecordActivityIfEnabled();
    }

    // An assembly works on its product type; otherwise the first entity sets the type.
    private int WorkType(Station place) => _missing is not null ? _outputType : place.Items[place.Head].Type;

    // The processing time is drawn when processing starts, after any setup.
    private void StartProcessing(Station place, int type, double now)
    {
        place.SettingUp = false;
        place.StartedAt = now;
        if (place.StageIndex > 0)
        {
            _stageActions?[place.StageIndex - 1]?.Fire(TriggerMoment.Enter, TimeEntity(place));
            place.CompletionAt = Run.AfterSampledDelay(_stages[place.StageIndex - 1].Time, ref _service);
        }
        else if (_usesTimeExpressions && ProcessExpression(type) is { } expression)
            place.CompletionAt = AfterExpressionDelay(expression, TimeEntity(place));
        else if (_timeSlot >= 0)
        {
            var drawn = _timesByType is not null && _timesByType.TryGetValue(type, out var time)
                ? DistributionSampler.Sample(time, ref _service)
                : _constantTime ?? DistributionSampler.Sample(_processingTime, ref _service);
            place.CompletionAt = Run.AfterDelay(drawn * TimeEntity(place).Attribute(_timeSlot));
        }
        else if (_timesByType is not null && _timesByType.TryGetValue(type, out var typeTime))
            place.CompletionAt = Run.AfterSampledDelay(typeTime, ref _service);
        else
            place.CompletionAt = _constantTime is { } constant ? Run.AfterDelay(constant) : Run.AfterSampledDelay(_processingTime, ref _service);
        ScheduleProcessing(place, now);
        RecordActivityIfEnabled();
    }

    private void ScheduleProcessing(Station place, double now)
    {
        place.WorkDuration = place.CompletionAt - now;
        ScheduleEvent(place.CompletionAt, place.Completion, CompletionKind(place), -1);
    }

    private CalendarEventKind CompletionKind(Station place) => place.SettingUp ? CalendarEventKind.SetupComplete
        : place.StageIndex < _stages.Count ? CalendarEventKind.ProcessStageComplete : CalendarEventKind.ProcessComplete;

    private BoundExpression BindTime(ExpressionDistribution distribution) =>
        Expressions.Compile(new ExpressionDefinition(distribution.Text));

    private BoundExpression? ProcessExpression(int type)
    {
        return _timesByType?.ContainsKey(type) == true
            ? _timeExpressionsByType?.GetValueOrDefault(type)
            : _processingExpression;
    }

    private double AfterExpressionDelay(BoundExpression expression, in FlowEntity entity)
    {
        const string context = "tiempo de proceso";
        var delay = Expressions.Evaluate(expression, entity, context);
        if (delay < 0) throw Expressions.Fault(context, "el tiempo de proceso no puede ser negativo.");
        if (_timeSlot >= 0) delay *= entity.Attribute(_timeSlot);
        if (delay < 0 || !double.IsFinite(delay) || !double.IsFinite(Run.Now + delay))
            throw Expressions.Fault(context, "el tiempo de proceso debe ser finito y no negativo.");
        return Run.Now + delay;
    }

    /// <summary>The entity whose attribute sets the time: the oldest part of an assembly, otherwise the first.</summary>
    private FlowEntity TimeEntity(Station place)
    {
        if (_missing is null) return place.Items[place.Head];
        var oldest = 0;
        for (var i = 1; i < place.Count; i++)
            if (place.Items[i].CreatedAt < place.Items[oldest].CreatedAt) oldest = i;
        return place.Items[oldest];
    }

    /// <summary>Progress of the work under way in each place that is working.</summary>
    internal IEnumerable<WorkMotion> Motion()
    {
        var stopped = Stopped;
        for (var i = 0; i < _stations.Length; i++)
        {
            var place = _stations[i];
            if (!place.Working || place.WaitingOperators || place.WorkDuration <= 0) continue;
            var remaining = stopped ? place.RemainingWork : place.CompletionAt - Run.Now;
            yield return new WorkMotion(Id, Math.Clamp(1 - remaining / place.WorkDuration, 0, 1), place.SettingUp, i)
            {
                StageIndex = place.StageIndex,
                Stage = place.StageIndex > 0 ? _stages[place.StageIndex - 1].Name : null
            };
        }
    }

    private void OnCompletion(Station place)
    {
        // The calendar cannot cancel: a completion planned before a stop arrives stale.
        var now = Run.Now;
        if (Stopped || !place.Working || place.WaitingOperators || now < place.CompletionAt) return;
        if (place.SettingUp)
        {
            _setupTime += now - place.StartedAt;
            place.SettingUp = false;
            place.SetupPending = false;
            Triggers?.Fire(TriggerMoment.SetupComplete, TimeEntity(place));
            if (place.HoldingOperators && _operatorUse!.Mode == OperatorMode.Setup) ReleaseOperators(place);
            BeginStretch(place, now);
            return;
        }
        _busyTime += now - place.StartedAt;
        if (place.StageIndex > 0) _stageActions?[place.StageIndex - 1]?.Fire(TriggerMoment.ProcessComplete, TimeEntity(place));
        if (place.StageIndex < _stages.Count)
        {
            var next = _stages[place.StageIndex];
            if (place.HoldingOperators && (next.Automatic || next.Team is not null ||
                (place.StageIndex > 0 && _stages[place.StageIndex - 1].Team is not null)))
                ReleaseOperators(place);
            place.StageIndex++;
            BeginStretch(place, now);
            return;
        }
        Triggers?.Fire(TriggerMoment.ProcessComplete, TimeEntity(place));
        if (place.HoldingOperators) ReleaseOperators(place);
        _processedCount += place.Count;
        if (_pack) Pack(place);
        else if (_unpack) Unpack(place);
        else if (_keepParts)
        {
            for (var i = 0; i < place.Count; i++)
                place.Items[i] = place.Items[i] with { PreferredDestination = PreselectOnEntry(place.Items[i]) };
            _partCounts!.CopyTo(_missing!, 0);
        }
        else if (_missing is not null) Assemble(place);
        else if (_splitCount > 0) SplitEntity(place);
        place.Working = false;
        place.Releasing = true;
        _finished.Enqueue(place);
        _batchCount++;
        IsBlocked = true;
        RecordActivityIfEnabled();
        Run.RequestTransfer(this);
        Run.DrainTransfers();
    }

    // The parts become one product that inherits from the oldest part (first received on ties).
    private void Assemble(Station place)
    {
        var items = place.Items;
        var oldest = 0;
        for (var i = 1; i < place.Count; i++)
            if (items[i].CreatedAt < items[oldest].CreatedAt) oldest = i;
        var product = Run.CreateDerived(items[oldest], _outputType);
        for (var i = 0; i < place.Count; i++)
        {
            Run.RecordConsumed(items[i]);
            items[i] = default;
        }
        Run.Recording?.Enter(product, Id);
        items[0] = product with { PreferredDestination = PreselectOnEntry(product) };
        _content += 1 - place.Count;
        place.Head = 0;
        place.Count = 1;
        _partCounts!.CopyTo(_missing!, 0);
    }

    // One entity becomes _splitCount: the original and copies, or new entities of _splitType.
    private void SplitEntity(Station place)
    {
        var original = place.Items[place.Head];
        var first = 0;
        if (_splitType == 0) first = 1;
        else Run.RecordConsumed(original);
        for (var i = first; i < _splitCount; i++)
        {
            var piece = Run.CreateDerived(original, _splitType == 0 ? original.Type : _splitType);
            Run.Recording?.Enter(piece, Id);
            place.Items[i] = piece with { PreferredDestination = PreselectOnEntry(piece) };
        }
        _content += _splitCount - place.Count;
        place.Head = 0;
        place.Count = _splitCount;
    }

    private void OnFailure(Simulation _)
    {
        var now = Run.Now;
        _failureCount++;
        var stopped = Stopped;
        _down.Set(now, true);
        if (!stopped) Halt(now);
        Triggers?.Fire(TriggerMoment.Failure);
        RecordActivityIfEnabled();
        ScheduleEvent(Run.AfterSampledDelay(_breakdowns!.RepairTime, ref _repairs), _repair, CalendarEventKind.Repair);
    }

    private void OnRepair(Simulation _)
    {
        var now = Run.Now;
        _down.Set(now, false);
        Triggers?.Fire(TriggerMoment.Repair);
        if (!Stopped) Resume(now);
        if (Open) Reopen(now);
        ScheduleNextFailure();
        RecordActivityIfEnabled();
        Run.DrainTransfers();
    }

    private void ScheduleNextFailure() =>
        ScheduleEvent(Run.AfterSampledDelay(_breakdowns!.TimeBetweenFailures, ref _failures), _failure, CalendarEventKind.Failure);

    /// <summary>Freezes the work under way: places waiting for operators withdraw and ask again afterwards.</summary>
    private void Halt(double now)
    {
        IsBlocked = false; // nothing leaves a stopped machine
        if (_waitingStations > 0) _operatorWait.Set(now, false);
        List<IOperatorClient>? withdrawn = null;
        foreach (var place in _stations)
        {
            if (place.WaitingOperators) (withdrawn ??= []).Add(place);
            else if (place.Working)
            {
                // Borrowed operators stay with the machine while it is stopped.
                if (place.SettingUp) _setupTime += now - place.StartedAt;
                else _busyTime += now - place.StartedAt;
                place.RemainingWork = place.CompletionAt - now;
            }
        }
        if (withdrawn is not null)
            foreach (var group in withdrawn.GroupBy(client => ((Station)client).TeamPool!))
                group.Key.Cancel(group.ToArray());
        UpdateIdle(now);
        _collecting.Set(now, false);
    }

    /// <summary>The frozen work goes on with what was left; finished entities may leave again.</summary>
    private void Resume(double now)
    {
        foreach (var place in _stations)
        {
            if (place.WaitingOperators)
            {
                place.WaitingOperators = false;
                _waitingStations--;
                BeginStretch(place, now);
            }
            else if (place.Working)
            {
                // Never earlier than the original plan, so a stale completion event cannot finish it
                // (rounding could otherwise move it backwards).
                place.StartedAt = now;
                place.CompletionAt = Math.Max(place.CompletionAt, Run.AfterDelay(place.RemainingWork));
                ScheduleEvent(place.CompletionAt, place.Completion, CompletionKind(place), -1);
            }
        }
        if (_finished.Count == 0) return;
        IsBlocked = true;
        Run.RequestTransfer(this);
    }

    /// <summary>The machine takes entities and starts work again: a batch whose wait ran out starts now.</summary>
    private void Reopen(double now)
    {
        if (IsCollecting)
        {
            _collecting.Set(now, true);
            if (_maxWait is not null && now >= _deadlineAt) StartBatch(Single, now);
        }
        UpdateIdle(now);
        NotifyUpstream();
    }

    private void UpdateIdle(double now) => _idle.Set(now, _content == 0 && Open);

    private void OnShiftEnd(Simulation _)
    {
        var now = Run.Now;
        _offShift.Set(now, true);
        UpdateIdle(now);
        _collecting.Set(now, false);
        if (_shifts!.AtEnd == ShiftEnd.Pause) ScheduleEvent(now, _freeze, CalendarEventKind.ShiftPause, FreezePriority);
        if (++_period == _periods.Length && _shifts.Repeats)
        {
            _period = 0;
            _cycle++;
        }
        if (_period < _periods.Length)
            ScheduleEvent(_cycle * _shifts.Cycle + _periods[_period].Start, _shiftStart, CalendarEventKind.ShiftStart, ShiftPriority);
        RecordActivityIfEnabled();
    }

    private void OnFreeze(Simulation _)
    {
        var stopped = Stopped;
        _paused = true;
        if (!stopped) Halt(Run.Now);
        RecordActivityIfEnabled();
        Run.DrainTransfers();
    }

    private void OnShiftStart(Simulation _)
    {
        var now = Run.Now;
        var stopped = Stopped;
        _offShift.Set(now, false);
        _paused = false;
        if (stopped && !Stopped) Resume(now);
        if (Open) Reopen(now);
        ScheduleShiftEnd();
        RecordActivityIfEnabled();
        Run.DrainTransfers();
    }

    /// <summary>Plans the end of the current work period; one that runs into the next cycle's first period goes on.</summary>
    private void ScheduleShiftEnd()
    {
        var cycle = _shifts!.Cycle;
        var last = _periods.Length - 1;
        if (_shifts.Repeats && _periods[0].Start == 0 && _periods[last].End == cycle)
        {
            if (last == 0) return; // works the whole cycle
            if (_period == last)
            {
                _period = 0;
                _cycle++;
            }
        }
        ScheduleEvent(_cycle * cycle + _periods[_period].End, _shiftEnd, CalendarEventKind.ShiftEnd, ShiftPriority);
    }

    protected override FlowEntity Remove()
    {
        var place = _finished.Peek();
        var entity = place.Items[place.Head];
        place.Items[place.Head++] = default;
        _content--;
        if (--place.Count == 0)
        {
            place.Head = 0;
            place.Releasing = false;
            _finished.Dequeue();
            if (_stations.Length > 1) _free++;
            UpdateIdle(Run.Now);
        }
        return entity;
    }

    internal override void AfterTransfer()
    {
        base.AfterTransfer();
        RecordActivityIfEnabled();
    }

    private void RecordActivityIfEnabled()
    {
        if (Run.Recording is { SpansCutAt: null } recording) RecordActivity(recording);
    }

    internal void RecordActivity(RunRecording recording)
    {
        var state = Snapshot();
        var activity = state.IsDown ? MachineActivity.Down
            : state.IsOffShift && !state.IsProcessing && !state.IsSettingUp ? MachineActivity.OffShift
            : state.IsSettingUp ? MachineActivity.SettingUp
            : state.IsBlocked || state.IsWaitingTransport ? MachineActivity.Blocked
            : state.IsProcessing ? MachineActivity.Working : MachineActivity.Idle;
        var stage = activity == MachineActivity.Working && _stages.Count > 0 && _stations.Length == 1
            ? Single.StageIndex == 0 ? "Proceso base" : $"{Single.StageIndex} · {_stages[Single.StageIndex - 1].Name}"
            : null;
        recording.SetActivity(Id, activity, stage);
    }

    internal override NodeSnapshot Snapshot()
    {
        var now = Run.Now;
        var stopped = Stopped;
        double busy = _busyTime, setup = _setupTime;
        bool processing = false, settingUp = false, coming = false;
        long? current = null;
        foreach (var place in _stations)
        {
            if (current is null && place.Count > 0) current = place.Items[place.Head].Id;
            coming |= place.OperatorsOnTheWay && place.WaitingOperators;
            if (stopped || !place.Working || place.WaitingOperators) continue;
            if (place.SettingUp)
            {
                settingUp = true;
                setup += now - place.StartedAt;
            }
            else
            {
                processing = true;
                busy += now - place.StartedAt;
            }
        }
        // Per place, so that busy time over observed time is the utilization.
        busy /= _stations.Length;
        return base.Snapshot() with
        {
            CurrentEntityId = current,
            IsProcessing = processing,
            IsBlocked = _finished.Count > 0 && !stopped,
            BusyTime = busy,
            IdleTime = _idle.TimeAt(now),
            Utilization = now == 0 ? 0 : busy / now,
            IsDown = IsDown,
            DownTime = _down.TimeAt(now),
            FailureCount = _failureCount,
            IsSettingUp = settingUp,
            SetupTime = setup / _stations.Length,
            SetupCount = _setupCount,
            IsCollecting = IsCollecting && Open,
            CollectingTime = _collecting.TimeAt(now),
            BatchDeadline = IsCollecting && _maxWait.HasValue ? _deadlineAt : null,
            BatchCount = _batchCount,
            ProcessedCount = _processedCount,
            Assembles = _missing is not null,
            IsWaitingOperator = _waitingStations > 0 && !stopped,
            IsOperatorComing = coming && !stopped,
            OperatorWaitTime = _operatorWait.TimeAt(now),
            IsOffShift = OffShift,
            OffShiftTime = _offShift.TimeAt(now)
        };
    }
}
