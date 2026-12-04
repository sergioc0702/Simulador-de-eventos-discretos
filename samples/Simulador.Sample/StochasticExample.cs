using Simulador.Engine;
using Simulador.Model;

internal static class StochasticExample
{
    /// <summary>M/M/1 queue (exponential arrivals and service) compared with queueing theory.</summary>
    internal static void Run()
    {
        const double arrivalRate = 0.8, serviceRate = 1.0, horizon = 500_000;
        var definition = new NetworkDefinition(
            new SourceNodeDefinition("llegadas", new SourceDefinition(0, new ExponentialDistribution(1 / arrivalRate), long.MaxValue),
                RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("servidor")),
            new ProcessorNodeDefinition("servidor", new ProcessorDefinition(new ExponentialDistribution(1 / serviceRate)),
                RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida"));
        var rho = arrivalRate / serviceRate;
        Console.WriteLine("Cola M/M/1: llegadas exponenciales (λ = 0,8/s) y servicio exponencial (μ = 1/s).");
        Console.WriteLine($"Horizonte {horizon:N0} s. Tres semillas para ver la variación entre corridas.\n");
        Console.WriteLine($"{"",-26}{"Teoría",10}{"Semilla 1",12}{"Semilla 2",12}{"Semilla 3",12}");
        var runs = new[] { 1, 2, 3 }.Select(seed =>
        {
            var run = new NetworkRun(definition, seed);
            run.RunUntil(horizon);
            return run;
        }).ToArray();
        Row("Utilización", rho, runs.Select(run => run.GetNodeSnapshot("servidor").Utilization));
        Row("Permanencia media W (s)", 1 / (serviceRate - arrivalRate), runs.Select(run => run.GetStatistics().MeanCompletedTimeInSystem));
        Row("Espera en cola Wq (s)", rho / (serviceRate - arrivalRate), runs.Select(run => run.GetStatistics().MeanCompletedWaitingTime));
        Row("Cola media Lq", rho * rho / (1 - rho), runs.Select(run => run.GetNodeSnapshot("cola").MeanContent));
        Row("En sistema medio L", rho / (1 - rho), runs.Select(run => run.GetStatistics().MeanWorkInProcess));
        Console.WriteLine("\nLas diferencias con la teoría son variación estadística de una corrida finita, no un error.");
    }

    private static void Row(string label, double theory, IEnumerable<double> values) =>
        Console.WriteLine($"{label,-26}{theory,10:F3}{string.Concat(values.Select(value => $"{value,12:F3}"))}");
}
