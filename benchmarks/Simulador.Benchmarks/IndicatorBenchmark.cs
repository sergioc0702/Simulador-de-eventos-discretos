using System.Diagnostics;
using System.Text.Json;
using Simulador.Application;
using Simulador.Application.Execution;
using Simulador.Model;

internal static class IndicatorBenchmark
{
    public static async Task RunAsync()
    {
        var nodes = new List<FlowNodeDefinition>();
        for (int i = 0; i < 300; i++)
        {
            nodes.Add(new SourceNodeDefinition($"a{i}", new SourceDefinition(0, 10, 4), RoutingDefinition.To($"z{i}")));
            nodes.Add(new SinkNodeDefinition($"z{i}"));
        }
        var session = new RunSession(new SimulationProject("Indicadores", new NetworkDefinition(nodes.ToArray()), new RunSettings(40)));
        await session.RunAsync();
        string[] ids = ["z299", "a0", "z150"];
        for (int i = 0; i < 100; i++) session.Indicators(ids);
        const int iterations = 2000;
        long checksum = 0;
        var watch = new Stopwatch();
        var baseline = GC.GetAllocatedBytesForCurrentThread();
        watch.Start();
        for (int i = 0; i < iterations; i++)
        {
            var cards = session.Indicators(ids);
            if (cards.Count != 3 || cards[0].Window.Id != "a0" || cards[2].Window.Id != "z299")
                throw new InvalidOperationException("Selección de indicadores incorrecta.");
            for (int j = 0; j < cards.Count; j++) checksum += cards[j].Window.Transferred;
        }
        watch.Stop();
        var bytes = GC.GetAllocatedBytesForCurrentThread() - baseline;
        if (session.Latest.CompletedCount != 1200 || checksum != iterations * 12)
            throw new InvalidOperationException("El total de piezas no coincide.");
        Console.WriteLine(JsonSerializer.Serialize(new { Nodes = nodes.Count, Iterations = iterations,
            Completed = session.Latest.CompletedCount, Checksum = checksum,
            ElapsedMilliseconds = watch.Elapsed.TotalMilliseconds, AllocatedBytes = bytes }));
    }
}
