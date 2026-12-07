using Simulador.Engine;
using Simulador.Model;

namespace Simulador.Application.Execution;

internal static class ProjectRunFactory
{
    internal static NetworkRun Create(SimulationProject project) => Create(project, project.Run.Seed);

    internal static NetworkRun Create(SimulationProject project, int seed, bool inspectEvents = false)
    {
        project.Validate();
        return new NetworkRun(project.Network, seed, new SimulationOptions
        {
            MaxEventsAtSameTime = project.Run.MaxEventsAtSameTime,
            MaxTransfersAtSameTime = project.Run.MaxTransfersAtSameTime
        }, PlantGeometry.UsesDistances(project.Network) ? PlantGeometry.Points(project) : null, inspectEvents, project.ProcessFlows);
    }
}
