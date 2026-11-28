using Simulador.Model;

namespace Simulador.Application;

public sealed record RunSettings(double Horizon = 3600, int Seed = 42,
    int MaxEventsAtSameTime = 1_000_000, int MaxTransfersAtSameTime = 1_000_000)
{
    public void Validate()
    {
        if (!double.IsFinite(Horizon) || Horizon < 0) throw new ArgumentOutOfRangeException(nameof(Horizon));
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
