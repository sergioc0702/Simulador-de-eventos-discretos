using Simulador.Engine;
using Simulador.Model;

if (args is ["--network"])
{
    NetworkExample.Run();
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
if (args.Length != 0) throw new ArgumentException("Expected no arguments, --network, --persistence, or --project <path>.");

var definition = new ProductionLineDefinition(
    new SourceDefinition(FirstArrivalTime: 0, ArrivalInterval: 10, Count: 4),
    new QueueDefinition(),
    new ProcessorDefinition(ProcessingTime: 4),
    new SinkDefinition());

var run = new ProductionLineRun(definition);
run.RunUntil(40);
var result = run.GetSnapshot();
Console.WriteLine("Generador → Cola FIFO → Máquina → Salida");
Console.WriteLine($"Tiempo simulado: {result.Time:G} s");
Console.WriteLine($"Creadas: {result.CreatedCount}; salidas: {result.CompletedCount}");
Console.WriteLine($"En cola: {result.WaitingCount}; en proceso: {result.InServiceCount}");
Console.WriteLine($"Espera media de completadas: {result.MeanCompletedWaitingTime:G} s");
Console.WriteLine($"Permanencia media de completadas: {result.MeanCompletedTimeInSystem:G} s");
Console.WriteLine($"Tiempo ocupado: {result.BusyTime:G} s; utilización: {result.Utilization:P0}");
Console.WriteLine($"Inactividad: {result.IdleTime:G} s; producción media: {result.Throughput:G} entidades/s");
Console.WriteLine($"Contenido medio del sistema: {result.MeanWorkInProcess:G}; máximo: {result.MaxWorkInProcess}");
Console.WriteLine($"Cola media: {result.MeanWaitingCount:G}; máximo instantáneo: {result.MaxWaitingCount}");
