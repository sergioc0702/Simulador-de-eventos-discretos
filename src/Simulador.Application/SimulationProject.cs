using Simulador.Model;

namespace Simulador.Application;

/// <summary>
/// <see cref="WarmUp"/> seconds are run but not measured; <see cref="Replications"/> independent runs
/// use seeds Seed, Seed + 1, … With one replication and no warm-up the run is the usual one.
/// </summary>
public sealed record RunSettings(double Horizon = 3600, int Seed = 42,
    int MaxEventsAtSameTime = 1_000_000, int MaxTransfersAtSameTime = 1_000_000)
{
    public const int MaxReplications = 1000;
    public double WarmUp { get; init; }
    public int Replications { get; init; } = 1;

    public void Validate()
    {
        if (!double.IsFinite(Horizon) || Horizon < 0) throw new ArgumentOutOfRangeException(nameof(Horizon));
        if (!double.IsFinite(WarmUp) || WarmUp < 0 || (WarmUp > 0 && WarmUp >= Horizon))
            throw new ArgumentOutOfRangeException(nameof(WarmUp), WarmUp, "The warm-up must be finite, nonnegative and shorter than the horizon.");
        if (Replications is < 1 or > MaxReplications)
            throw new ArgumentOutOfRangeException(nameof(Replications), Replications, $"Use between 1 and {MaxReplications} replications.");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxEventsAtSameTime);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxTransfersAtSameTime);
    }
}

public sealed record SimulationProject(string Name, NetworkDefinition Network, RunSettings Run, ProjectLayout? Layout = null)
{
    public void Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(Name);
        ArgumentNullException.ThrowIfNull(Network);
        ArgumentNullException.ThrowIfNull(Run);
        Run.Validate();
        Network.Validate();
        Layout?.Validate(Network.Nodes.Select(node => node.Id));
    }
}
