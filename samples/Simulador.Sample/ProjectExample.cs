using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Simulador.Engine;

internal static class ProjectExample
{
    internal static async Task SaveLoadAndRunAsync()
    {
        var project = new SimulationProject("Línea de referencia", new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 10, 4), RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
            new ProcessorNodeDefinition("maquina", new ProcessorDefinition(4), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")), new RunSettings(40));
        var service = new ProjectService(new JsonProjectStore());
        var control = service.CreateRun(project);
        control.RunUntil(project.Run.Horizon);
        Directory.CreateDirectory("artifacts");
        var path = Path.GetFullPath(Path.Combine("artifacts", "reference.sim.json"));
        await service.SaveAsync(path, project);
        var loaded = await service.OpenAsync(path);
        var restored = service.CreateRun(loaded);
        restored.RunUntil(loaded.Run.Horizon);
        if (control.GetStatistics() != restored.GetStatistics() ||
            !control.GetSnapshot().Nodes.SequenceEqual(restored.GetSnapshot().Nodes))
            throw new InvalidOperationException("Los resultados cambiaron después de guardar y abrir.");
        Console.WriteLine($"Proyecto guardado y reabierto: {path}");
        Console.WriteLine("La configuración y los resultados coinciden con la corrida original.");
        Print(loaded, restored);
    }

    internal static async Task<int> OpenAndRunAsync(string path)
    {
        try
        {
            var service = new ProjectService(new JsonProjectStore());
            var project = await service.OpenAsync(path);
            var run = service.CreateRun(project);
            run.RunUntil(project.Run.Horizon);
            Print(project, run);
            return 0;
        }
        catch (Exception error) when (error is ProjectFormatException or IOException or UnauthorizedAccessException or ArgumentException)
        {
            Console.Error.WriteLine($"No se pudo abrir el proyecto: {error.Message}");
            return 1;
        }
    }

    private static void Print(SimulationProject project, NetworkRun run)
    {
        var result = run.GetStatistics();
        Console.WriteLine($"{project.Name}; semilla={project.Run.Seed}; horizonte={project.Run.Horizon:G} s");
        Console.WriteLine($"Creadas={run.CreatedCount}; salidas={run.CompletedCount}; pendientes={result.WorkInProcess}");
        Console.WriteLine($"Permanencia media={result.MeanCompletedTimeInSystem:G} s; WIP medio={result.MeanWorkInProcess:G}");
        Console.WriteLine($"Estadísticas válidas={result.IsValid}; estancado={run.IsStalled}");
    }
}
