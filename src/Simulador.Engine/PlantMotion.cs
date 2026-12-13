using Simulador.Model;

namespace Simulador.Engine;

/// <summary>
/// What moves on the plant at <see cref="Time"/>, for drawing: parts on belts, transport vehicles and
/// the work under way in machines. Reading it changes nothing in the run.
/// </summary>
public sealed record PlantMotion(double Time, IReadOnlyList<BeltMotion> Belts, IReadOnlyList<VehicleMotion> Vehicles,
    IReadOnlyList<WorkMotion> Work)
{
    /// <summary>Operators of groups that walk.</summary>
    public IReadOnlyList<OperatorMotion> Operators { get; init; } = [];
    /// <summary>The types of the first parts waiting in each queue that has any.</summary>
    public IReadOnlyList<WaitingMotion> Waiting { get; init; } = [];
    /// <summary>The types of what each loaded vehicle carries.</summary>
    public IReadOnlyList<CargoMotion> Cargo { get; init; } = [];
    public IReadOnlyList<StorageMotion> Storage { get; init; } = [];
}

/// <summary>Metres from the start of the belt of each part on it, the front first.</summary>
public readonly record struct BeltMotion(string NodeId, IReadOnlyList<double> Positions)
{
    /// <summary>The type of each part, in the order of <see cref="Positions"/>.</summary>
    public IReadOnlyList<int> Types { get; init; } = [];
}

/// <summary>Where a vehicle of a transporter group is, how many parts it carries and whether it is travelling.</summary>
public readonly record struct VehicleMotion(string PoolId, int Vehicle, PlantPoint Position, int Load, bool Moving)
{
    public bool Loaded => Load > 0;
}

/// <summary>The types of the parts on board a vehicle that carries any, in loading order.</summary>
public readonly record struct CargoMotion(string PoolId, int Vehicle, IReadOnlyList<int> Types);

/// <summary>The types of the first parts waiting in a queue, at most <see cref="MaxShown"/>, front first.</summary>
public readonly record struct WaitingMotion(string NodeId, IReadOnlyList<int> Types)
{
    public const int MaxShown = 32;
}

/// <summary>Where an operator of a walking group is and whether it is on its way to a machine.</summary>
public readonly record struct OperatorMotion(string PoolId, int Operator, PlantPoint Position, bool Walking);

/// <summary>
/// Fraction done of the current preparation or processing in a place of a machine (frozen while stopped);
/// <paramref name="Place"/> is 0 unless the machine works on several entities at once.
/// </summary>
public readonly record struct WorkMotion(string NodeId, double Progress, bool SettingUp, int Place = 0)
{
    public int StageIndex { get; init; }
    public string? Stage { get; init; }
}
