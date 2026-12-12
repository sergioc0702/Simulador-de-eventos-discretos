using Simulador.Engine.Randomness;
using Simulador.Engine.Flow;
using Simulador.Model;

namespace Simulador.Engine;

public static class ArrivalPreview
{
    // Independent stream with the same seed as SourceState. Never advance a running simulation.
    public static IReadOnlyList<double> Times(string id, SourceDefinition source, int seed)
    {
        var clock = source.Schedule is { } schedule ? new WorkClock(schedule) : null;
        var stream = new RandomStream(StreamSeed.Derive(seed, id, StreamPurpose.Arrival));
        var time = clock?.Next(source.FirstArrivalTime) ?? source.FirstArrivalTime;
        var result = new List<double>(5);
        if (source.Quantity <= 0) throw new ArgumentException("Indica una cantidad positiva por llegada.");
        for (long made = 0; made < source.Count && result.Count < 5; made += source.Quantity)
        {
            result.Add(time);
            var delay = DistributionSampler.Sample(source.ArrivalInterval, ref stream);
            time = clock?.Add(time, delay) ?? time + delay;
        }
        return result;
    }
}
