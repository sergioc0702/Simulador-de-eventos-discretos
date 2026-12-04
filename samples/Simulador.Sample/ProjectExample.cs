using Simulador.Application;
using Simulador.Application.Execution;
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
        var runner = new ProjectRunner();
        var control = (await runner.RunAsync(project)).Snapshot;
        Directory.CreateDirectory("artifacts");
        var path = Path.GetFullPath(Path.Combine("artifacts", "reference.sim.json"));
        await service.SaveAsync(path, project);
        var loaded = await service.OpenAsync(path);
        var restored = (await runner.RunAsync(loaded)).Snapshot;
        if (control.Statistics != restored.Statistics || !control.Nodes.SequenceEqual(restored.Nodes))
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
            var result = await new ProjectRunner().RunAsync(project);
            Print(project, result.Snapshot);
            return 0;
        }
        catch (Exception error) when (error is ProjectFormatException or IOException or UnauthorizedAccessException or ArgumentException)
        {
            Console.Error.WriteLine($"No se pudo abrir el proyecto: {error.Message}");
            return 1;
        }
    }

    private static void Print(SimulationProject project, NetworkSnapshot run)
    {
        var result = run.Statistics;
        Console.WriteLine($"{project.Name}; semilla={project.Run.Seed}; horizonte={project.Run.Horizon:G} s");
        Console.WriteLine($"Creadas={run.CreatedCount}; salidas={run.CompletedCount}; pendientes={result.WorkInProcess}");
        Console.WriteLine($"Permanencia media={result.MeanCompletedTimeInSystem:G} s; WIP medio={result.MeanWorkInProcess:G}");
        Console.WriteLine($"Estadísticas válidas={result.IsValid}; estancado={run.IsStalled}");
    }
}
