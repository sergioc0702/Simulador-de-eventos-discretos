using Simulador.Engine;
using Simulador.Model;

if (args is ["--network"])
{
    NetworkExample.Run();
    return;
}
if (args is ["--stochastic"])
{
    StochasticExample.Run();
    return;
}
if (args is ["--persistence"])
{
    await ProjectExample.SaveLoadAndRunAsync();
    return;
}
if (args is ["--project", var projectPath])
{
    Environment.ExitCode = await ProjectExample.OpenAndRunAsync(projectPath);
    return;
}
if (args.Length != 0) throw new ArgumentException("Expected no arguments, --network, --stochastic, --persistence, or --project <path>.");

var definition = new NetworkDefinition(
    new SourceNodeDefinition("entrada", new SourceDefinition(FirstArrivalTime: 0, ArrivalInterval: 10, Count: 4),
        RoutingDefinition.To("cola")),
    new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
    new ProcessorNodeDefinition("maquina", new ProcessorDefinition(ProcessingTime: 4), RoutingDefinition.To("salida")),
    new SinkNodeDefinition("salida"));

var run = new NetworkRun(definition);
run.RunUntil(40);
var stats = run.GetStatistics();
var queue = run.GetNodeSnapshot("cola");
var machine = run.GetNodeSnapshot("maquina");
Console.WriteLine("Generador → Cola FIFO → Máquina → Salida");
Console.WriteLine($"Tiempo simulado: {run.Now:G} s");
Console.WriteLine($"Creadas: {run.CreatedCount}; salidas: {run.CompletedCount}");
Console.WriteLine($"En cola: {queue.Content}; en proceso: {machine.Content}");
Console.WriteLine($"Espera media de completadas: {stats.MeanCompletedWaitingTime:G} s");
Console.WriteLine($"Permanencia media de completadas: {stats.MeanCompletedTimeInSystem:G} s");
Console.WriteLine($"Tiempo ocupado: {machine.BusyTime:G} s; utilización: {machine.Utilization:P0}");
Console.WriteLine($"Inactividad: {machine.IdleTime:G} s; producción media: {stats.Throughput:G} entidades/s");
Console.WriteLine($"Contenido medio del sistema: {stats.MeanWorkInProcess:G}; máximo: {stats.MaxWorkInProcess}");
Console.WriteLine($"Cola media: {queue.MeanContent:G}; máximo instantáneo: {queue.MaxContent}");
