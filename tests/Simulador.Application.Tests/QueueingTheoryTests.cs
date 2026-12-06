using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;
using Xunit.Abstractions;

namespace Simulador.Application.Tests;

/// <summary>
/// Validation against queueing theory: models whose steady-state means have exact formulas
/// (M/M/1, Erlang C, Pollaczek–Khinchine, Jackson networks and Cobham's priority classes).
/// Every case runs 20 replications of 400 000 s with 40 000 s of warm-up and the project seed (42).
/// A comparison passes when the formula lies inside the simulated mean ± t·s/√n at the Bonferroni level
/// for all the comparisons of the class together (95 % joint), and the 95 % half-width is under 5 % of
/// the formula, so a wide interval cannot pass by itself. The figures are written to the test output.
/// </summary>
public sealed class QueueingTheoryTests(ITestOutputHelper output)
{
    private const int Comparisons = 37;
    private const int Replications = 20;
    private const double Horizon = 400_000, WarmUp = 40_000;
    private const long Unlimited = 100_000_000;

    [Fact]
    public async Task MM1_matches_the_closed_formulas()
    {
        // λ = 1/10 s, service exponential with mean 8 s: ρ = 0.8.
        var (wq, w, lq, l) = MMc(0.1, 8, 1);
        var experiment = await Run(Line(new ExponentialDistribution(10), new ProcessorDefinition(new ExponentialDistribution(8))));
        Check(experiment, "M/M/1 · en el sistema (L)", l, window => window.MeanWorkInProcess);
        Check(experiment, "M/M/1 · en cola (Lq)", lq, window => Node(window, "cola").MeanContent);
        Check(experiment, "M/M/1 · permanencia (W)", w, window => window.MeanTimeInSystem);
        Check(experiment, "M/M/1 · espera (Wq)", wq, window => window.MeanWaitingTime);
        Check(experiment, "M/M/1 · utilización (ρ)", 0.8, window => Node(window, "maquina").Utilization);
        Check(experiment, "M/M/1 · salidas por hora (λ)", 360, window => window.ThroughputPerHour);
    }

    [Fact]
    public async Task MMc_matches_Erlang_C()
    {
        // λ = 1/4 s, three places with exponential service of mean 10 s: a = 2.5, ρ = 0.833.
        var (wq, w, lq, l) = MMc(0.25, 10, 3);
        var experiment = await Run(Line(new ExponentialDistribution(4), new ProcessorDefinition(new ExponentialDistribution(10)) { Capacity = 3 }));
        Check(experiment, "M/M/3 · en el sistema (L)", l, window => window.MeanWorkInProcess);
        Check(experiment, "M/M/3 · en cola (Lq)", lq, window => Node(window, "cola").MeanContent);
        Check(experiment, "M/M/3 · permanencia (W)", w, window => window.MeanTimeInSystem);
        Check(experiment, "M/M/3 · espera (Wq)", wq, window => window.MeanWaitingTime);
        Check(experiment, "M/M/3 · utilización (ρ)", 2.5 / 3, window => Node(window, "maquina").Utilization);
        Check(experiment, "M/M/3 · en proceso (a)", 2.5, window => Node(window, "maquina").MeanContent);
    }

    [Fact]
    public async Task MD1_matches_Pollaczek_Khinchine()
    {
        // λ = 1/10 s, constant service of 8 s.
        var wq = PollaczekKhinchine(0.1, 8, 0);
        var experiment = await Run(Line(new ExponentialDistribution(10), new ProcessorDefinition(new ConstantDistribution(8))));
        Check(experiment, "M/D/1 · en el sistema (L)", 0.1 * (wq + 8), window => window.MeanWorkInProcess);
        Check(experiment, "M/D/1 · en cola (Lq)", 0.1 * wq, window => Node(window, "cola").MeanContent);
        Check(experiment, "M/D/1 · permanencia (W)", wq + 8, window => window.MeanTimeInSystem);
        Check(experiment, "M/D/1 · espera (Wq)", wq, window => window.MeanWaitingTime);
    }

    [Fact]
    public async Task MG1_with_uniform_service_matches_Pollaczek_Khinchine()
    {
        // λ = 1/10 s, service uniform between 4 and 12 s: mean 8, variance 64/12.
        var wq = PollaczekKhinchine(0.1, 8, 64.0 / 12);
        var experiment = await Run(Line(new ExponentialDistribution(10), new ProcessorDefinition(new UniformDistribution(4, 12))));
        Check(experiment, "M/G/1 · en el sistema (L)", 0.1 * (wq + 8), window => window.MeanWorkInProcess);
        Check(experiment, "M/G/1 · en cola (Lq)", 0.1 * wq, window => Node(window, "cola").MeanContent);
        Check(experiment, "M/G/1 · permanencia (W)", wq + 8, window => window.MeanTimeInSystem);
        Check(experiment, "M/G/1 · espera (Wq)", wq, window => window.MeanWaitingTime);
    }

    [Fact]
    public async Task Two_machines_in_series_match_Jackson()
    {
        // λ = 1/10 s; exponential machines of 6 s (ρ = 0.6) and 8 s (ρ = 0.8), each with its queue.
        var first = MMc(0.1, 6, 1);
        var second = MMc(0.1, 8, 1);
        var experiment = await Run(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, new ExponentialDistribution(10), Unlimited), RoutingDefinition.To("cola_1")),
            new QueueNodeDefinition("cola_1", new QueueDefinition(), RoutingDefinition.To("maquina_1")),
            new ProcessorNodeDefinition("maquina_1", new ProcessorDefinition(new ExponentialDistribution(6)), RoutingDefinition.To("cola_2")),
            new QueueNodeDefinition("cola_2", new QueueDefinition(), RoutingDefinition.To("maquina_2")),
            new ProcessorNodeDefinition("maquina_2", new ProcessorDefinition(new ExponentialDistribution(8)), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        Check(experiment, "Serie · en el sistema (L)", first.L + second.L, window => window.MeanWorkInProcess);
        Check(experiment, "Serie · permanencia (W)", first.W + second.W, window => window.MeanTimeInSystem);
        Check(experiment, "Serie · espera total (Wq)", first.Wq + second.Wq, window => window.MeanWaitingTime);
        Check(experiment, "Serie · cola 1 (Lq)", first.Lq, window => Node(window, "cola_1").MeanContent);
        Check(experiment, "Serie · cola 2 (Lq)", second.Lq, window => Node(window, "cola_2").MeanContent);
        Check(experiment, "Serie · utilización 1", 0.6, window => Node(window, "maquina_1").Utilization);
        Check(experiment, "Serie · utilización 2", 0.8, window => Node(window, "maquina_2").Utilization);
    }

    [Fact]
    public async Task A_rework_loop_matches_Jackson()
    {
        // λ0 = 1/10 s; after an exponential machine of 6 s, 20 % go back to the queue:
        // λ = λ0 / 0.8 = 1/8 s, ρ = 0.75; time in system = L / λ0.
        var (_, _, lq, l) = MMc(0.125, 6, 1);
        var experiment = await Run(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, new ExponentialDistribution(10), Unlimited), RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
            new ProcessorNodeDefinition("maquina", new ProcessorDefinition(new ExponentialDistribution(6)),
                new RoutingDefinition(RoutingRule.Weighted, new RouteDefinition("salida", 8), new RouteDefinition("cola", 2))),
            new SinkNodeDefinition("salida")));
        Check(experiment, "Retrabajo · en el sistema (L)", l, window => window.MeanWorkInProcess);
        Check(experiment, "Retrabajo · en cola (Lq)", lq, window => Node(window, "cola").MeanContent);
        Check(experiment, "Retrabajo · permanencia (L/λ0)", l / 0.1, window => window.MeanTimeInSystem);
        Check(experiment, "Retrabajo · espera total (Lq/λ0)", lq / 0.1, window => window.MeanWaitingTime);
        Check(experiment, "Retrabajo · utilización (ρ)", 0.75, window => Node(window, "maquina").Utilization);
        Check(experiment, "Retrabajo · salidas por hora (λ0)", 360, window => window.ThroughputPerHour);
    }

    [Fact]
    public async Task Two_priority_classes_match_Cobham()
    {
        // λ = 1/10 s split evenly into type 1 (priority 0, served first) and type 2 (priority 1);
        // the same exponential service of 8 s for both, without preemption.
        const double lambda = 0.1, mean = 8;
        var residual = lambda * (2 * mean * mean) / 2;          // W0 = Σ λi E[Si²] / 2
        var firstLoad = lambda / 2 * mean;                      // σ1 = 0.4
        var urgentWait = residual / (1 - firstLoad);
        var normalWait = residual / ((1 - firstLoad) * (1 - lambda * mean));
        var network = new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, new ExponentialDistribution(10), Unlimited)
            {
                Types = [new TypeShare(1, 1), new TypeShare(2, 1)]
            }, RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(Discipline: QueueDiscipline.Priority), RoutingDefinition.To("maquina")),
            new ProcessorNodeDefinition("maquina", new ProcessorDefinition(new ExponentialDistribution(mean)), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida"))
        {
            Types = [new EntityTypeDefinition(1, "Urgente") { Priority = 0 }, new EntityTypeDefinition(2, "Normal") { Priority = 1 }]
        };
        var experiment = await Run(network);
        Check(experiment, "Prioridades · espera tipo 1 (Wq1)", urgentWait, window => Type(window, 1).MeanWaitingTime);
        Check(experiment, "Prioridades · espera tipo 2 (Wq2)", normalWait, window => Type(window, 2).MeanWaitingTime);
        Check(experiment, "Prioridades · permanencia tipo 1 (W1)", urgentWait + mean, window => Type(window, 1).MeanTimeInSystem);
        Check(experiment, "Prioridades · permanencia tipo 2 (W2)", normalWait + mean, window => Type(window, 2).MeanTimeInSystem);
    }

    [Fact]
    public void The_formulas_give_the_textbook_values()
    {
        Assert.Equal((32, 40, 3.2, 4), Round(MMc(0.1, 8, 1)));
        // Erlang C for a = 2.5 and c = 3: P(wait) = 15.625 / 22.25.
        var erlang = MMc(0.25, 10, 3);
        Assert.Equal(15.625 / 22.25 / 0.05, erlang.Wq, 9);
        Assert.Equal(16, PollaczekKhinchine(0.1, 8, 0), 9);
        Assert.Equal(52.0 / 3, PollaczekKhinchine(0.1, 8, 64.0 / 12), 9);
    }

    private static (double, double, double, double) Round((double Wq, double W, double Lq, double L) values) =>
        (Math.Round(values.Wq, 9), Math.Round(values.W, 9), Math.Round(values.Lq, 9), Math.Round(values.L, 9));

    /// <summary>M/M/c with Erlang C: waiting and sojourn times, and mean numbers in queue and in the system.</summary>
    private static (double Wq, double W, double Lq, double L) MMc(double lambda, double meanService, int servers)
    {
        var offered = lambda * meanService;
        var load = offered / servers;
        double below = 0, term = 1;
        for (var k = 0; k < servers; k++)
        {
            below += term;
            term *= offered / (k + 1);
        }
        var waiting = term / (1 - load);
        var probability = waiting / (below + waiting);
        var wq = probability / (servers / meanService - lambda);
        return (wq, wq + meanService, lambda * wq, lambda * (wq + meanService));
    }

    /// <summary>Mean wait in queue of M/G/1: λ·E[S²] / (2·(1 − ρ)).</summary>
    private static double PollaczekKhinchine(double lambda, double mean, double variance) =>
        lambda * (variance + mean * mean) / (2 * (1 - lambda * mean));

    private static NetworkDefinition Line(Distribution arrivals, ProcessorDefinition machine) => new(
        new SourceNodeDefinition("entrada", new SourceDefinition(0, arrivals, Unlimited), RoutingDefinition.To("cola")),
        new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
        new ProcessorNodeDefinition("maquina", machine, RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida"));

    private static async Task<ExperimentResult> Run(NetworkDefinition network)
    {
        var project = new SimulationProject("Teoría de colas", network, new RunSettings(Horizon) { WarmUp = WarmUp, Replications = Replications });
        var result = await new ProjectRunner().RunAsync(project);
        Assert.Equal(ExecutionStatus.Completed, result.Status);
        return result.Experiment!;
    }

    private void Check(ExperimentResult experiment, string label, double theory, Func<WindowStatistics, double> measure)
    {
        var values = experiment.Replications.Select(replication => measure(replication.Window)).ToArray();
        Assert.Equal(Replications, values.Length);
        Assert.All(values, value => Assert.True(double.IsFinite(value), label));
        var mean = values.Average();
        var error = Math.Sqrt(values.Sum(value => (value - mean) * (value - mean)) / (values.Length - 1) / values.Length);
        var halfWidth = StudentT.Quantile(0.975, values.Length - 1) * error;
        var tolerance = StudentT.Quantile(1 - 0.05 / (2 * Comparisons), values.Length - 1) * error;
        var deviation = (mean - theory) / theory;
        output.WriteLine($"{label}: teoría {theory:0.####} · simulado {mean:0.####} ± {halfWidth:0.####} · desvío {deviation:+0.00 %;-0.00 %} · a {(mean - theory) / error:+0.00;-0.00} errores estándar");
        Assert.True(halfWidth <= 0.05 * Math.Abs(theory), $"{label}: el intervalo (±{halfWidth}) es demasiado ancho para juzgar {theory}.");
        Assert.True(Math.Abs(mean - theory) <= tolerance, $"{label}: la teoría {theory} queda fuera de {mean} ± {tolerance}.");
    }

    private static NodeWindow Node(WindowStatistics window, string id) => window.Nodes.Single(node => node.Id == id);
    private static TypeWindow Type(WindowStatistics window, int type) => window.Types.Single(row => row.Type == type);
}
