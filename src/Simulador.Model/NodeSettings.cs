using System.Collections.Immutable;
using Simulador.Model.Expressions;
using System.Collections.ObjectModel;

namespace Simulador.Model;

// Settings shared by network nodes. Validation runs through NetworkDefinition.Validate.
internal static class DefinitionValidation
{
    internal static void NonnegativeFinite(double value, string name)
    {
        if (!double.IsFinite(value) || value < 0)
            throw new ArgumentOutOfRangeException(name, value, "Expected finite, nonnegative seconds.");
    }
}

/// <summary>
/// The interval counts from the moment the previous entity leaves the source.
/// <see cref="Types"/> assigns entity types by weight; without it every entity is type 1.
/// </summary>
public sealed record SourceDefinition(double FirstArrivalTime, Distribution ArrivalInterval, long Count, int Priority = 0)
{
    public int Quantity { get; init; } = 1;
    public bool IndependentArrivals { get; init; }
    private readonly ReadOnlyCollection<TypeShare>? _types;

    public IReadOnlyList<TypeShare>? Types { get => _types; init => _types = TypedList.Copy(value); }
    /// <summary>
    /// Optional periods in which arrivals happen: the interval only runs inside them, and a first arrival
    /// outside moves to the start of the next period. Its <see cref="ShiftDefinition.AtEnd"/> must be Finish.
    /// </summary>
    public ShiftDefinition? Schedule { get; init; }
    /// <summary>
    /// Optional arrival table: when set, parts arrive by its rows and <see cref="FirstArrivalTime"/> and
    /// <see cref="ArrivalInterval"/> are not used. <see cref="Count"/> still caps the total.
    /// </summary>
    public ArrivalTable? Table { get; init; }
    public string? TableName { get; init; }
    private readonly ReadOnlyCollection<AttributeAssignment>? _attributes;
    /// <summary>Attributes given to each entity when it is created, in order; null means none.</summary>
    public IReadOnlyList<AttributeAssignment>? Attributes { get => _attributes; init => _attributes = TypedList.Copy(value); }

    public void Validate()
    {
        DefinitionValidation.NonnegativeFinite(FirstArrivalTime, nameof(FirstArrivalTime));
        ArgumentNullException.ThrowIfNull(ArrivalInterval);
        ArrivalInterval.Validate(nameof(ArrivalInterval));
        ArgumentOutOfRangeException.ThrowIfNegative(Count);
        if (Quantity is < 1 or > 100000) throw new ArgumentException("Usa de 1 a 100000 piezas por llegada.");
        if ((IndependentArrivals || Count == long.MaxValue) && Table is null && TableName is null && ArrivalInterval is ConstantDistribution { Value: 0 })
            throw new ArgumentException("Las llegadas independientes o ilimitadas requieren un intervalo positivo.");
        Schedule?.Validate();
        if (Schedule is { Repeats: false })
            throw new ArgumentException("El horario de entrada necesita un ciclo repetitivo.");
        if (Schedule is { AtEnd: not ShiftEnd.Finish })
            throw new ArgumentException("A source schedule only sets when arrivals happen; it cannot pause.", nameof(Schedule));
        Table?.Validate();
        if (TableName is not null && (Table is not null || Schedule is not null))
            throw new ArgumentException("Usa un único origen para las llegadas de la entrada.");
        if (Schedule is not null && Table is not null)
            throw new ArgumentException("A source uses either a schedule or an arrival table, not both.", nameof(Table));
        if (_attributes is not null)
        {
            foreach (var attribute in _attributes)
            {
                if (attribute is null) throw new ArgumentException("Attributes cannot be null.", nameof(Attributes));
                attribute.Validate();
            }
            if (_attributes.GroupBy(attribute => (attribute.Name, attribute.Type)).FirstOrDefault(group => group.Count() > 1) is { } twice)
                throw new ArgumentException($"The attribute '{twice.Key.Name}' is given twice to the same entities.", nameof(Attributes));
        }
        if (_types is null) return;
        var total = 0d;
        foreach (var share in _types)
        {
            if (share is null) throw new ArgumentException("Type shares cannot be null.", nameof(Types));
            TypedList.ValidType(share.Type, nameof(Types));
            if (!double.IsFinite(share.Weight) || share.Weight < 0)
                throw new ArgumentOutOfRangeException(nameof(Types), share.Weight, "Type weights must be finite and nonnegative.");
            total += share.Weight;
        }
        if (!double.IsFinite(total) || total <= 0)
            throw new ArgumentOutOfRangeException(nameof(Types), total, "Type weights must add up to a finite value greater than zero.");
        TypedList.Unique(_types.Select(share => share.Type), nameof(Types));
    }

    public bool Equals(SourceDefinition? other) =>
        other is not null && FirstArrivalTime.Equals(other.FirstArrivalTime) && Equals(ArrivalInterval, other.ArrivalInterval)
        && Quantity == other.Quantity && IndependentArrivals == other.IndependentArrivals && Count == other.Count && Priority == other.Priority && TypedList.SameItems(_types, other._types)
        && Equals(Schedule, other.Schedule) && Equals(Table, other.Table) && TableName == other.TableName && TypedList.SameItems(_attributes, other._attributes);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Quantity); hash.Add(IndependentArrivals); hash.Add(FirstArrivalTime); hash.Add(ArrivalInterval); hash.Add(Count); hash.Add(Priority); hash.Add(Schedule); hash.Add(Table); hash.Add(TableName);
        TypedList.AddItems(ref hash, _attributes);
        TypedList.AddItems(ref hash, _types);
        return hash.ToHashCode();
    }
}
public enum QueueDiscipline { Fifo, Priority, Lifo, Random, Attribute }
public sealed record QueueDefinition(int? Capacity = null, QueueDiscipline Discipline = QueueDiscipline.Fifo)
{
    public int ReleaseSize { get; init; } = 1;
    public double? ReleaseWait { get; init; }
    public string? SortAttribute { get; init; }
    public bool StackItems { get; init; }

    public void Validate()
    {
        if (ReleaseSize < 1 || (Capacity > 0 && ReleaseSize > Capacity))
            throw new ArgumentException("El lote de la cola debe caber en su capacidad.");
        if (ReleaseWait is { } wait && (ReleaseSize == 1 || wait <= 0 || !double.IsFinite(wait)))
            throw new ArgumentException("Usa una espera positiva con un lote de al menos dos piezas.");
        if (Discipline == QueueDiscipline.Attribute && string.IsNullOrWhiteSpace(SortAttribute))
            throw new ArgumentException("Elige el atributo para ordenar la cola.");
        if (Capacity is <= 0) throw new ArgumentOutOfRangeException(nameof(Capacity));
        if (!Enum.IsDefined(Discipline)) throw new ArgumentOutOfRangeException(nameof(Discipline));
    }
}

/// <summary>
/// Clock time between failures, counted from the end of the previous repair (from t = 0 for the
/// first), and the repair duration. A failure interrupts processing, which resumes afterwards.
/// </summary>
public sealed record BreakdownDefinition(Distribution TimeBetweenFailures, Distribution RepairTime)
{
    internal void Validate()
    {
        ArgumentNullException.ThrowIfNull(TimeBetweenFailures, nameof(TimeBetweenFailures));
        ArgumentNullException.ThrowIfNull(RepairTime, nameof(RepairTime));
        TimeBetweenFailures.Validate(nameof(TimeBetweenFailures));
        RepairTime.Validate(nameof(RepairTime));
        if (TimeBetweenFailures is ConstantDistribution { Value: <= 0 })
            throw new ArgumentOutOfRangeException(nameof(TimeBetweenFailures), "A constant time between failures must be greater than zero.");
    }
}

/// <summary>
/// The machine collects <paramref name="Size"/> entities and processes them together with one
/// processing time. With <paramref name="MaxWait"/> it starts an incomplete batch that many seconds
/// after its first entity entered.
/// </summary>
public sealed record BatchDefinition(int Size, double? MaxWait = null)
{
    internal void Validate()
    {
        if (Size < 1) throw new ArgumentOutOfRangeException(nameof(Size), Size, "A batch holds at least one entity.");
        if (MaxWait is { } wait) DefinitionValidation.NonnegativeFinite(wait, nameof(MaxWait));
    }
}

/// <summary><paramref name="Count"/> entities of <paramref name="Type"/> in an assembly recipe.</summary>
public sealed record PartCount(int Type, int Count)
{
    public string? Origin { get; init; }
}

/// <summary>
/// The machine collects the parts of the recipe and, after processing, turns them into one entity
/// of <see cref="OutputType"/>. Parts the recipe already has wait upstream; a part of a type
/// outside the recipe faults the run. The product keeps the creation time, waiting time and
/// priority of its oldest part.
/// </summary>
public sealed record AssemblyDefinition
{
    /// <summary>Upper bound on the parts of one recipe, so the machine's buffer stays reasonable.</summary>
    public const int MaxParts = 100_000;
    private readonly ReadOnlyCollection<PartCount>? _parts;

    public AssemblyDefinition(int outputType, params PartCount[] parts)
    {
        OutputType = outputType;
        _parts = TypedList.Copy(parts);
    }

    public int OutputType { get; init; }
    public bool KeepParts { get; init; }
    public bool PackIntoContainer { get; init; }
    public IReadOnlyList<PartCount> Parts => (IReadOnlyList<PartCount>?)_parts ?? [];
    public int TotalParts => _parts?.Sum(part => part.Count) ?? 0;

    internal void Validate()
    {
        TypedList.ValidType(OutputType, nameof(OutputType));
        if (_parts is null) throw new ArgumentException("An assembly recipe needs at least one part.", nameof(Parts));
        var total = 0L;
        foreach (var part in _parts)
        {
            if (part is null) throw new ArgumentException("Recipe parts cannot be null.", nameof(Parts));
            TypedList.ValidType(part.Type, nameof(Parts));
            if (part.Count < 1) throw new ArgumentOutOfRangeException(nameof(Parts), part.Count, "Each part needs a count of at least one.");
            total += part.Count;
        }
        if (total > MaxParts) throw new ArgumentOutOfRangeException(nameof(Parts), total, $"A recipe holds at most {MaxParts} parts.");
        foreach (var group in _parts.GroupBy(p => p.Type))
            if (group.Count() > 1 && (group.Any(p => string.IsNullOrWhiteSpace(p.Origin)) ||
                group.Select(p => p.Origin).Distinct().Count() != group.Count() || PackIntoContainer && group.Key == OutputType))
                throw new ArgumentException("Usa orígenes distintos para cada componente repetido y una sola caja.");
        if (PackIntoContainer && KeepParts) throw new ArgumentException("Elige entre agrupar o empacar.");
        if (PackIntoContainer && (_parts.Count < 2 || !_parts.Any(part => part.Type == OutputType && part.Count == 1)))
            throw new ArgumentException("Empacar requiere un contenedor vacío del tipo indicado y piezas de otro tipo.", nameof(Parts));
    }

    public bool Equals(AssemblyDefinition? other) =>
        other is not null && OutputType == other.OutputType && KeepParts == other.KeepParts && PackIntoContainer == other.PackIntoContainer
        && TypedList.SameItems(_parts, other._parts);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(OutputType);
        hash.Add(PackIntoContainer); hash.Add(KeepParts);
        TypedList.AddItems(ref hash, _parts);
        return hash.ToHashCode();
    }
}

/// <summary>
/// After processing, one entity becomes <paramref name="Count"/>: without <paramref name="OutputType"/>
/// the original plus copies of its type; with it, new entities of that type replace the original.
/// New entities keep the original's creation time, waiting time and priority.
/// </summary>
public sealed record SplitDefinition(int Count, int? OutputType = null)
{
    public const int MaxCount = 100_000;
    public int? UnpackLimit { get; init; }
    public bool ReverseOrder { get; init; }
    public bool UnpackContainer { get; init; }

    internal void Validate()
    {
        if (UnpackLimit is <= 0 || (!UnpackContainer && (UnpackLimit.HasValue || ReverseOrder)))
            throw new ArgumentException("Indica una cantidad positiva para el desempaque.");
        if (UnpackContainer && (Count != 1 || OutputType is not null))
            throw new ArgumentException("Desempacar usa la cantidad y los tipos que trae el contenedor.");
        if (Count is < 1 or > MaxCount)
            throw new ArgumentOutOfRangeException(nameof(Count), Count, $"A split produces between 1 and {MaxCount} entities.");
        if (OutputType is { } type) TypedList.ValidType(type, nameof(OutputType));
    }
}

public enum SetupMode { OnTypeChange, Always }

/// <summary>Number of interchangeable operators in a group.</summary>
/// <summary>
/// An accumulating belt: <paramref name="Length"/> metres at <paramref name="Speed"/> metres per second,
/// with at least <paramref name="Spacing"/> metres between consecutive entities.
/// </summary>
public sealed record ConveyorDefinition(double Length, double Speed, double Spacing)
{
    public const int MaxCapacity = 100_000;

    /// <summary>Entities that fit, one every <see cref="Spacing"/> from the start to the end.</summary>
    public int Capacity => (int)Math.Min(Math.Floor(Length / Spacing) + 1, int.MaxValue);
    public double TravelTime => Length / Speed;
    private readonly ImmutableArray<ConveyorCheckpoint> _checkpoints = [];
    public ImmutableArray<ConveyorCheckpoint> Checkpoints
    {
        get => _checkpoints;
        init => _checkpoints = value.IsDefaultOrEmpty ? ImmutableArray<ConveyorCheckpoint>.Empty : value;
    }

    public bool Equals(ConveyorDefinition? other) => other is not null && Length.Equals(other.Length) &&
        Speed.Equals(other.Speed) && Spacing.Equals(other.Spacing) && Checkpoints.AsSpan().SequenceEqual(other.Checkpoints.AsSpan());

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Length);
        hash.Add(Speed);
        hash.Add(Spacing);
        foreach (var point in Checkpoints) hash.Add(point);
        return hash.ToHashCode();
    }

    internal void Validate()
    {
        Positive(Length, nameof(Length));
        Positive(Speed, nameof(Speed));
        Positive(Spacing, nameof(Spacing));
        if (Spacing > Length)
            throw new ArgumentOutOfRangeException(nameof(Spacing), Spacing, "The spacing between entities cannot exceed the length of the conveyor.");
        if (Math.Floor(Length / Spacing) + 1 > MaxCapacity)
            throw new ArgumentOutOfRangeException(nameof(Spacing), Spacing, $"A conveyor holds at most {MaxCapacity} entities.");
        ValidateCheckpoints();
    }

    public void ValidateCheckpoints()
    {
        if (Checkpoints.IsDefaultOrEmpty) return;
        if (Checkpoints.Length > 64) throw new ArgumentException("Usa como máximo 64 puntos por cinta.");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var positions = new HashSet<double>();
        foreach (var point in Checkpoints)
        {
            if (string.IsNullOrWhiteSpace(point.Name) || point.Name.Length > 60 || !names.Add(point.Name.Trim()))
                throw new ArgumentException("Escribe un nombre distinto de 1 a 60 caracteres para cada punto de la cinta.");
            if (!double.IsFinite(point.Position) || point.Position <= 0 || point.Position >= Length || !positions.Add(point.Position))
                throw new ArgumentException($"«{point.Name}»: usa una distancia distinta, mayor que cero y menor que el largo de la cinta.");
            if (!double.IsFinite(point.Dwell) || point.Dwell < 0)
                throw new ArgumentException($"«{point.Name}»: indica una espera de cero o más segundos.");
        }
    }

    private static void Positive(double value, string name)
    {
        if (!double.IsFinite(value) || value <= 0)
            throw new ArgumentOutOfRangeException(name, value, "Conveyor length, speed and spacing must be finite and greater than zero.");
    }
}

/// <summary>
/// <paramref name="Count"/> interchangeable operators. With <paramref name="WalkSpeed"/> (metres per
/// second) each one has a place on the plant and walks to the machine before working; without it they
/// are at the machine at once.
/// </summary>
/// <summary>
/// A rack of <paramref name="Bays"/> × <paramref name="Levels"/> slots. Each part stays at least
/// <paramref name="MinimumStay"/> (no minimum when null); parts that are ready leave in the order they
/// became ready, so one still staying never holds back the others.
/// </summary>
public sealed record StorageDefinition(int Bays, int Levels, Distribution? MinimumStay = null)
{
    public const int MaxBays = 1000, MaxLevels = 100;
    public int Capacity => Bays * Levels;
    public StoragePickPlan? Picking { get; init; }

    internal void Validate()
    {
        if (Bays is < 1 or > MaxBays) throw new ArgumentOutOfRangeException(nameof(Bays), Bays, $"A storage has between 1 and {MaxBays} bays.");
        if (Levels is < 1 or > MaxLevels) throw new ArgumentOutOfRangeException(nameof(Levels), Levels, $"A storage has between 1 and {MaxLevels} levels.");
        MinimumStay?.Validate(nameof(MinimumStay));
    }
}

public enum OperatorDispatchMode { Fifo, Priority, PreemptivePriority, PreemptiveTasks }

public sealed record OperatorPoolDefinition(int Count, double? WalkSpeed = null)
{
    public const int MaxCount = 10_000;
    public OperatorDispatchMode Dispatch { get; init; }
    /// <summary>Walking operators that are free and not called go back to the centre of their group.</summary>
    public bool ReturnHome { get; init; }

    internal void Validate()
    {
        if (Count is < 1 or > MaxCount)
            throw new ArgumentOutOfRangeException(nameof(Count), Count, $"An operator group has between 1 and {MaxCount} operators.");
        if (WalkSpeed is { } speed && (!double.IsFinite(speed) || speed <= 0))
            throw new ArgumentOutOfRangeException(nameof(WalkSpeed), WalkSpeed, "Walking speed must be finite and greater than zero.");
        if (ReturnHome && WalkSpeed is null)
            throw new ArgumentException("Only operators that walk can go back to their group.", nameof(ReturnHome));
        if (!Enum.IsDefined(Dispatch) || (WalkSpeed is null && Dispatch is OperatorDispatchMode.PreemptivePriority or OperatorDispatchMode.PreemptiveTasks))
            throw new ArgumentException("Activa el desplazamiento para interrumpir trayectos de operarios.", nameof(Dispatch));
    }
}

/// <summary>
/// <paramref name="Count"/> vehicles that move at <paramref name="Speed"/> metres per second and take
/// <paramref name="LoadTime"/> and <paramref name="UnloadTime"/> seconds at each end of a trip. One entity per trip.
/// </summary>
public sealed record TransporterPoolDefinition(int Count, double Speed, double LoadTime = 0, double UnloadTime = 0)
{
    public const int MaxCount = 1000, MaxCapacity = 1000;
    /// <summary>
    /// Parts a vehicle carries at once. At an origin it also loads the next parts that are ready
    /// there, without waiting to fill up, and delivers them in loading order, one stop per destination.
    /// </summary>
    public int Capacity { get; init; } = 1;
    /// <summary>Vehicles that are free and have no request go back to the centre of their group.</summary>
    public bool ReturnHome { get; init; }
    public AgvBatteryDefinition? Battery { get; init; }

    internal void Validate()
    {
        if (Count is < 1 or > MaxCount)
            throw new ArgumentOutOfRangeException(nameof(Count), Count, $"A transporter group has between 1 and {MaxCount} vehicles.");
        if (!double.IsFinite(Speed) || Speed <= 0)
            throw new ArgumentOutOfRangeException(nameof(Speed), Speed, "Transporter speed must be finite and greater than zero.");
        if (!double.IsFinite(LoadTime) || LoadTime < 0)
            throw new ArgumentOutOfRangeException(nameof(LoadTime), LoadTime, "Loading time must be finite and at least zero.");
        if (!double.IsFinite(UnloadTime) || UnloadTime < 0)
            throw new ArgumentOutOfRangeException(nameof(UnloadTime), UnloadTime, "Unloading time must be finite and at least zero.");
        if (Capacity is < 1 or > MaxCapacity)
            throw new ArgumentOutOfRangeException(nameof(Capacity), Capacity, $"A vehicle carries between 1 and {MaxCapacity} parts.");
        Battery?.Validate();
        if (Battery is not null && Capacity != 1)
            throw new ArgumentException("Configura una pieza por viaje en el grupo con batería AGV.");
    }
}

/// <summary>Which stretch of work needs operators: processing, setup, or both (held from setup start to processing end).</summary>
public enum OperatorMode { Processing, Setup, SetupAndProcessing }

/// <summary>
/// The machine borrows <paramref name="Count"/> operators of group <paramref name="PoolId"/> for the
/// stretch given by <paramref name="Mode"/> and waits while they are busy. Requests are served in
/// strict arrival order.
/// </summary>
public sealed record OperatorUse(string PoolId, int Count = 1, OperatorMode Mode = OperatorMode.Processing)
{
    public int Priority { get; init; }
}

/// <summary>
/// Preparation before processing: when the entity type differs from the previous entity's (the
/// first entity needs none), or before every entity. The entity occupies the machine meanwhile.
/// </summary>
public sealed record SetupDefinition(Distribution Time, SetupMode Mode = SetupMode.OnTypeChange)
{
    internal void Validate()
    {
        ArgumentNullException.ThrowIfNull(Time, nameof(Time));
        Time.Validate(nameof(Time));
        if (!Enum.IsDefined(Mode)) throw new ArgumentOutOfRangeException(nameof(Mode));
    }
}

/// <summary>What a machine does with the work under way when a work period ends.</summary>
public enum ShiftEnd
{
    /// <summary>Work already started goes on until it is done; nothing new starts.</summary>
    Finish,
    /// <summary>Work stops, as in a failure, and goes on with what was left at the next work period.</summary>
    Pause
}

/// <summary>Seconds from the start of the cycle: work from <paramref name="Start"/> until just before <paramref name="End"/>.</summary>
public sealed record WorkPeriod(double Start, double End);

/// <summary>
/// The work periods of a machine within a cycle of <paramref name="Cycle"/> seconds that repeats from
/// time 0. Outside them the machine takes no entities and starts no work. Periods are in order and do not
/// overlap; two that touch, also across the end of the cycle, work as one.
/// </summary>
public sealed record ShiftDefinition(double Cycle, IReadOnlyList<WorkPeriod> Periods)
{
    public const int MaxPeriods = 1000;
    /// <summary>A year, so that cycles of a day or a week fit with room.</summary>
    public const double MaxCycle = 366 * 24 * 3600;
    private readonly ReadOnlyCollection<WorkPeriod> _periods = Array.AsReadOnly((Periods ?? []).ToArray());

    public IReadOnlyList<WorkPeriod> Periods { get => _periods; init => _periods = Array.AsReadOnly((value ?? []).ToArray()); }
    public ShiftEnd AtEnd { get; init; } = ShiftEnd.Finish;
    public bool Repeats { get; init; } = true;

    /// <summary>Seconds of work in each cycle.</summary>
    public double WorkPerCycle => _periods.Sum(period => period.End - period.Start);

    internal void Validate()
    {
        if (!double.IsFinite(Cycle) || Cycle <= 0 || Repeats && Cycle > MaxCycle)
            throw new ArgumentOutOfRangeException(nameof(Cycle), Cycle, "The cycle must be finite and greater than zero. Repeating cycles allow up to one year.");
        if (Repeats && _periods.Count is 0 or > MaxPeriods)
            throw new ArgumentException($"A shift has between 1 and {MaxPeriods} work periods.", nameof(Periods));
        var previousEnd = 0d;
        foreach (var period in _periods)
        {
            if (period is null) throw new ArgumentException("Work periods cannot be null.", nameof(Periods));
            if (!double.IsFinite(period.Start) || !double.IsFinite(period.End) || period.Start < previousEnd || period.End <= period.Start || period.End > Cycle)
                throw new ArgumentException("Work periods must be in order within the cycle, each ending after it starts, without overlapping.", nameof(Periods));
            previousEnd = period.End;
        }
        if (!Enum.IsDefined(AtEnd)) throw new ArgumentOutOfRangeException(nameof(AtEnd));
    }

    public bool Equals(ShiftDefinition? other) =>
        other is not null && Cycle == other.Cycle && AtEnd == other.AtEnd && Repeats == other.Repeats && _periods.SequenceEqual(other._periods);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Cycle);
        hash.Add(AtEnd);
        hash.Add(Repeats);
        foreach (var period in _periods) hash.Add(period);
        return hash.ToHashCode();
    }
}

/// <summary><paramref name="Quantity"/> parts at <paramref name="Time"/> seconds; without a type they take the source's type mix.</summary>
public sealed record ArrivalRow(double Time, int Quantity, int? Type = null);

/// <summary>
/// Arrivals at set times, in order of time (rows at the same time keep their order). Without a
/// <see cref="Cycle"/> the times count from the start of the run; with one, they lie within the cycle
/// and the table repeats.
/// </summary>
public sealed record ArrivalTable(IReadOnlyList<ArrivalRow> Rows)
{
    public const int MaxRows = 10_000;
    public const int MaxQuantity = 100_000;
    private readonly ReadOnlyCollection<ArrivalRow> _rows = Array.AsReadOnly((Rows ?? []).ToArray());

    public IReadOnlyList<ArrivalRow> Rows { get => _rows; init => _rows = Array.AsReadOnly((value ?? []).ToArray()); }
    /// <summary>Seconds after which the table repeats; null means once.</summary>
    public double? Cycle { get; init; }
    /// <summary>Parts in one pass of the table.</summary>
    public long PerCycle => _rows.Sum(row => (long)row.Quantity);

    internal void Validate()
    {
        if (Cycle is { } cycle && (!double.IsFinite(cycle) || cycle <= 0 || cycle > ShiftDefinition.MaxCycle))
            throw new ArgumentOutOfRangeException(nameof(Cycle), cycle, "The cycle must be greater than zero and at most a year.");
        if (_rows.Count is 0 or > MaxRows)
            throw new ArgumentException($"An arrival table has between 1 and {MaxRows} rows.", nameof(Rows));
        var previous = 0d;
        foreach (var row in _rows)
        {
            if (row is null) throw new ArgumentException("Arrival rows cannot be null.", nameof(Rows));
            if (!double.IsFinite(row.Time) || row.Time < previous || row.Time >= (Cycle ?? double.PositiveInfinity))
                throw new ArgumentException("Arrival times must be finite, nonnegative, in order and before the end of the cycle.", nameof(Rows));
            if (row.Quantity is < 1 or > MaxQuantity)
                throw new ArgumentOutOfRangeException(nameof(Rows), row.Quantity, $"Each row brings between 1 and {MaxQuantity} parts.");
            if (row.Type is { } type) TypedList.ValidType(type, nameof(Rows));
            previous = row.Time;
        }
    }

    public bool Equals(ArrivalTable? other) => other is not null && Cycle == other.Cycle && _rows.SequenceEqual(other._rows);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Cycle);
        foreach (var row in _rows) hash.Add(row);
        return hash.ToHashCode();
    }
}

/// <summary>A named duration that extends the base processing time.</summary>
public sealed record ProcessingStage(string Name, Distribution Time)
{
    public string? OnStart { get; init; }
    public string? OnFinish { get; init; }
    public TriggerDefinition? Actions
    {
        get
        {
            if (OnStart is null && OnFinish is null) return null;
            var rules = ImmutableArray.CreateBuilder<LifecycleRule>();
            if (OnStart is { } start) rules.Add(new(TriggerMoment.Enter, [start]));
            if (OnFinish is { } finish) rules.Add(new(TriggerMoment.ProcessComplete, [finish]));
            return new TriggerDefinition([], []) { Lifecycle = rules.ToImmutable() };
        }
    }
    public OperatorUse? Team { get; init; }
    public bool Automatic { get; init; }
    public int Priority { get; init; }
}

/// <summary>A type listed in <see cref="TimesByType"/> uses its own time; others use <paramref name="ProcessingTime"/>.</summary>
public sealed record ProcessorDefinition(Distribution ProcessingTime)
{
    public const int MaxCapacity = 1000;
    private readonly ReadOnlyCollection<TypeTime>? _timesByType;
    private readonly ReadOnlyCollection<ProcessingStage>? _stages;

    public IReadOnlyList<ProcessingStage> Stages { get => _stages as IReadOnlyList<ProcessingStage> ?? []; init => _stages = TypedList.Copy(value); }

    /// <summary>
    /// Entities worked on at once, each in its own place with its own time; they leave in the order they finish.
    /// Excludes <see cref="Batch"/>, <see cref="Assembly"/> and <see cref="Split"/> when above 1.
    /// </summary>
    public int Capacity { get; init; } = 1;
    /// <summary>Optional work periods; null means the machine is always available.</summary>
    public ShiftDefinition? Shifts { get; init; }
    /// <summary>
    /// Optional attribute that multiplies the drawn time (of the first entity in a batch, of the oldest
    /// part in an assembly); null means the time is used as drawn.
    /// </summary>
    public string? TimeAttribute { get; init; }

    public IReadOnlyList<TypeTime>? TimesByType { get => _timesByType; init => _timesByType = TypedList.Copy(value); }
    /// <summary>Optional failures and repairs; null means the machine never fails.</summary>
    public BreakdownDefinition? Breakdowns { get; init; }
    /// <summary>Optional preparation time; null means the machine never prepares.</summary>
    public SetupDefinition? Setup { get; init; }
    /// <summary>Optional batch processing; null means one entity at a time.</summary>
    public BatchDefinition? Batch { get; init; }
    /// <summary>Optional assembly; excludes <see cref="Batch"/> and <see cref="Split"/>.</summary>
    public AssemblyDefinition? Assembly { get; init; }
    /// <summary>Optional split; excludes <see cref="Batch"/> and <see cref="Assembly"/>.</summary>
    public SplitDefinition? Split { get; init; }
    /// <summary>Optional operators the machine needs; checked against the network's groups.</summary>
    public OperatorUse? Operators { get; init; }

    internal void Validate()
    {
        ArgumentNullException.ThrowIfNull(ProcessingTime);
        if (ProcessingTime is not ExpressionDistribution) ProcessingTime.Validate(nameof(ProcessingTime));
        Breakdowns?.Validate();
        Setup?.Validate();
        Batch?.Validate();
        Assembly?.Validate();
        Split?.Validate();
        if ((Batch is null ? 0 : 1) + (Assembly is null ? 0 : 1) + (Split is null ? 0 : 1) > 1)
            throw new ArgumentException("A machine can batch, assemble or split, but only one of them.", nameof(Assembly));
        if (Capacity is < 1 or > MaxCapacity)
            throw new ArgumentOutOfRangeException(nameof(Capacity), Capacity, $"A machine works on between 1 and {MaxCapacity} entities at once.");
        if (Capacity > 1 && (Batch is not null || Assembly is not null || Split is not null))
            throw new ArgumentException("A machine that works on several entities at once cannot batch, assemble or split.", nameof(Capacity));
        Shifts?.Validate();
        foreach (var stage in Stages)
        {
            if (stage is null || string.IsNullOrWhiteSpace(stage.Name) || stage.Time is null or ExpressionDistribution)
                throw new ArgumentException("Cada etapa requiere un nombre y una distribución de tiempo.", nameof(Stages));
            if (stage.Team is { Priority: not 0 })
                throw new ArgumentException("Indica la prioridad en la etapa y no en su equipo.");
            if (stage.Automatic && stage.Team is not null)
                throw new ArgumentException("Una etapa automática no requiere operarios.");
            stage.Time.Validate(nameof(Stages));
        }
        if (_timesByType is null) return;
        foreach (var time in _timesByType)
        {
            if (time is null) throw new ArgumentException("Type times cannot be null.", nameof(TimesByType));
            TypedList.ValidType(time.Type, nameof(TimesByType));
            ArgumentNullException.ThrowIfNull(time.Time, nameof(TimesByType));
            if (time.Time is not ExpressionDistribution) time.Time.Validate(nameof(TimesByType));
        }
        TypedList.Unique(_timesByType.Select(time => time.Type), nameof(TimesByType));
    }

    public bool Equals(ProcessorDefinition? other) =>
        other is not null && Equals(ProcessingTime, other.ProcessingTime) && Equals(Breakdowns, other.Breakdowns) && Equals(Setup, other.Setup) && Equals(Batch, other.Batch)
        && Equals(Assembly, other.Assembly) && Equals(Split, other.Split) && Equals(Operators, other.Operators)
        && Capacity == other.Capacity && Equals(Shifts, other.Shifts) && TimeAttribute == other.TimeAttribute
        && TypedList.SameItems(_timesByType, other._timesByType) && TypedList.SameItems(_stages, other._stages);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(ProcessingTime);
        hash.Add(Breakdowns);
        hash.Add(Setup);
        hash.Add(Batch);
        hash.Add(Assembly);
        hash.Add(Split);
        hash.Add(Operators);
        hash.Add(Capacity);
        hash.Add(Shifts);
        hash.Add(TimeAttribute);
        TypedList.AddItems(ref hash, _timesByType);
        TypedList.AddItems(ref hash, _stages);
        return hash.ToHashCode();
    }
}
