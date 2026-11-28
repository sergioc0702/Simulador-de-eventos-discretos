using Simulador.Engine;

namespace Simulador.Application.Execution;

internal static class ProjectRunFactory
{
    internal static NetworkRun Create(SimulationProject project)
    {
        project.Validate();
        return new NetworkRun(project.Network, project.Run.Seed, new SimulationOptions
        {
            MaxEventsAtSameTime = project.Run.MaxEventsAtSameTime,
            MaxTransfersAtSameTime = project.Run.MaxTransfersAtSameTime
        });
    }
}
