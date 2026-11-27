using Simulador.Engine;
using Simulador.Model;

internal static class NetworkExample
{
    internal static void Run()
    {
        var split = new RoutingDefinition(RoutingRule.RoundRobin,
            new RouteDefinition("cola-a"), new RouteDefinition("cola-b"));
        var definition = new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 0, 12), split),
            new QueueNodeDefinition("cola-a", new QueueDefinition(1), RoutingDefinition.To("maquina-a")),
            new QueueNodeDefinition("cola-b", new QueueDefinition(1), RoutingDefinition.To("maquina-b")),
            new ProcessorNodeDefinition("maquina-a", new ProcessorDefinition(2), RoutingDefinition.To("salida")),
            new ProcessorNodeDefinition("maquina-b", new ProcessorDefinition(4), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida"));
        var run = new NetworkRun(definition);
        Console.WriteLine("Dos máquinas en paralelo, colas de capacidad 1 y reparto alternado entre destinos disponibles.");
        Console.WriteLine("Si ambas colas están llenas, la entrada retiene una entidad y pausa las llegadas.");
        run.RunUntil(5);
        Print(run.GetSnapshot());
        run.RunUntil(30);
        Print(run.GetSnapshot());
        if (run.CompletedCount != 12 || run.IsStalled || run.IsFaulted)
            throw new InvalidOperationException("El ejemplo no completó las doce entidades.");
    }

    private static void Print(NetworkSnapshot snapshot)
    {
        Console.WriteLine($"\nTiempo: {snapshot.Time:G} s; creadas: {snapshot.CreatedCount}; salidas: {snapshot.CompletedCount}");
        var stats = snapshot.Statistics;
        Console.WriteLine($"WIP medio={stats.MeanWorkInProcess:F3}; máximo={stats.MaxWorkInProcess}; " +
            $"producción={stats.Throughput:F3} entidades/s; permanencia media={stats.MeanCompletedTimeInSystem:F3} s");
        foreach (var node in snapshot.Nodes)
        {
            Console.WriteLine($"  {node.Id}: contenido={node.Content}, bloqueado={node.IsBlocked}, " +
                $"recibidas={node.ReceivedCount}, enviadas={node.DepartedCount}, " +
                $"contenido medio={node.MeanContent:F3}, máximo={node.MaxContent}, " +
                $"ocupado={node.BusyTime:G} s, bloqueo={node.BlockedTime:G} s, inactividad={node.IdleTime:G} s");
            if (node.Kind == FlowNodeKind.Queue)
                Console.WriteLine($"    Cola vacía: {node.EmptyTime:G} s; llena: {node.FullTime:G} s; " +
                    $"espera media de quienes salieron de la cola: {node.MeanWaitingTime:F3} s");
        }
        var live = snapshot.Nodes.Sum(node => (long)node.Content);
        Console.WriteLine($"Balance: {snapshot.CreatedCount} = {snapshot.CompletedCount} completadas + {live} presentes.");
    }
}
