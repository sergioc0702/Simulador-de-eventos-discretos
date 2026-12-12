using Simulador.Engine.Flow;

namespace Simulador.Engine;

public sealed record PoolTask(string Client, string Activity, int Units, int Priority, double Since, string Status);
public sealed record PoolReport(string Id, int Capacity, int Busy, int Waiting, IReadOnlyList<PoolTask> Tasks)
{
    public int Available => Capacity - Busy;
}

public sealed partial class NetworkRun
{
    public IReadOnlyList<PoolReport> InspectResources()
    {
        var pools = new List<PoolReport>();
        foreach (var node in _nodes)
            if (node is OperatorPoolState team) pools.Add(team.Inspect());
            else if (node is ResourceState resource) pools.Add(resource.Inspect());
        return pools.AsReadOnly();
    }
}
