using System.Globalization;
using System.Text;
using Simulador.Application.Analysis;
using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class ResultsCsvTests
{
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

    // Arrivals at 0, 10, 20, 30; processing 4 s; horizon 40.
    private static SimulationProject Reference(double warmUp = 0) => new("Referencia", new NetworkDefinition(
        new SourceNodeDefinition("entrada", new SourceDefinition(0, 10, 4), RoutingDefinition.To("cola")),
        new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
        new ProcessorNodeDefinition("maquina", new ProcessorDefinition(4), RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida")), new RunSettings(40) { WarmUp = warmUp });

    private static async Task<ExperimentResult> Run(SimulationProject project) => (await new ProjectRunner().RunAsync(project)).Experiment!;

    private static string[] Lines(string csv)
    {
        Assert.EndsWith("\r\n", csv);
        return csv[..^2].Split("\r\n");
    }

    [Fact]
    public async Task Elements_use_the_list_separator_and_the_decimal_mark_of_the_culture()
    {
        var experiment = await Run(Reference());
        var lines = Lines(ResultsCsv.Elements(experiment, Spanish));
        Assert.Equal("Elemento;Clase;Salidas;Salidas ±;Contenido medio;Contenido medio ±;Utilización (%);Utilización (%) ±;"
            + "Averías (%);Averías (%) ±;Preparación (%);Preparación (%) ±;Fuera de turno (%);Fuera de turno (%) ±", lines[0]);
        Assert.Equal(5, lines.Length);
        // One replication: no half-widths. Measures an element does not have stay empty.
        Assert.Equal("cola;Cola;4;;0;;;;;;;;;", lines[2]);
        Assert.Equal("maquina;Máquina;4;;0,4;;40;;0;;0;;0;", lines[3]);
        Assert.Equal("maquina,Máquina,4,,0.4,,40,,0,,0,,0,", Lines(ResultsCsv.Elements(experiment, English))[3]);
    }

    [Fact]
    public async Task With_replications_the_mean_and_the_half_width_have_their_own_columns()
    {
        var project = new SimulationProject("Línea", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, new ExponentialDistribution(3), long.MaxValue), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(new ExponentialDistribution(2.5)), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")), new RunSettings(2000, Seed: 5) { Replications = 4 });
        var experiment = await Run(project);
        var utilization = experiment.Summary.Nodes.Single(node => node.Id == "m").Utilization;
        var row = Lines(ResultsCsv.Elements(experiment, Spanish))[2].Split(';');
        Assert.Equal(((utilization.Mean * 100).ToString("G15", Spanish), (utilization.HalfWidth * 100).ToString("G15", Spanish)), (row[6], row[7]));
        Assert.Contains(",", row[6]);
    }

    [Fact]
    public void Values_that_do_not_exist_are_empty_and_overflows_are_written_out_of_range()
    {
        var window = new WindowStatistics(0, 3600, 5, double.PositiveInfinity, double.NaN, 12.5, [], []);
        var experiment = new ExperimentResult(0, 3600, 1, [new ReplicationResult(1, 7, window, false)]);
        var lines = Lines(ResultsCsv.Replications(experiment, Spanish));
        Assert.Equal("Réplica;Semilla;Salidas;Salidas por hora;En el sistema (medio);Espera media (s);Permanencia media (s)", lines[0]);
        Assert.Equal("1;7;5;5;fuera de rango;;12,5", lines[1]);
    }

    [Fact]
    public void Fields_with_the_separator_or_quotes_are_quoted()
    {
        var window = new WindowStatistics(0, 100, 3, 1, 2, 20, [], [new TypeWindow(1, 4, 3, 0, 1, 20, 2), new TypeWindow(2, 1, 0, 0, 1, double.NaN, double.NaN)]);
        var experiment = new ExperimentResult(0, 100, 1, [new ReplicationResult(1, 1, window, false)]);
        EntityTypeDefinition[] catalog = [new(1, "Tuerca \"M8\", fina")];
        var english = Lines(ResultsCsv.Types(experiment, catalog, English));
        Assert.Equal("Tipo,Nombre,Creadas,Creadas ±,Terminadas,Terminadas ±,Consumidas,Consumidas ±,En el sistema,En el sistema ±,"
            + "Permanencia media (s),Permanencia media (s) ±,Espera media (s),Espera media (s) ±", english[0]);
        Assert.Equal("1,\"Tuerca \"\"M8\"\", fina\",4,,3,,0,,1,,20,,2,", english[1]);
        Assert.Equal("2,,1,,0,,0,,1,,,,,", english[2]);
        Assert.Equal("1;\"Tuerca \"\"M8\"\", fina\";4;;3;;0;;1;;20;;2;", Lines(ResultsCsv.Types(experiment, catalog, Spanish))[1]);
    }

    [Fact]
    public async Task The_series_table_has_one_row_per_interval_and_marks_the_warm_up()
    {
        var experiment = await Run(Reference(warmUp: 5.1));
        var lines = Lines(ResultsCsv.Series(experiment.Series!, experiment.WarmUp, Spanish));
        Assert.Equal(1 + RunSeries.Intervals, lines.Length);
        Assert.Equal("Desde (s);Hasta (s);Calentamiento;En el sistema;Salidas por hora;Contenido · entrada;Contenido · cola;"
            + "Contenido · maquina;Utilización · maquina (%)", lines[0]);
        Assert.Equal("4;4,2;sí;0;18000;0;0;0;0", lines[1 + 20]);
        Assert.Equal("5;5,2;en parte;0;0;0;0;0;0", lines[1 + 25]);
        Assert.StartsWith("5,2;5,4;no;", lines[1 + 26]);
        Assert.Equal("39,8;40;no;0;0;0;0;0;0", lines[^1]);
    }

    [Fact]
    public void The_scenarios_table_has_one_row_per_scenario_and_measure()
    {
        var baseline = ScenarioComparisonTests.Experiment([1, 2, 3], [10, 12, 14]);
        var faster = ScenarioComparisonTests.Experiment([1, 2, 3], [20, 21, 23]);
        var lines = Lines(ResultsCsv.Scenarios([new Scenario("Base", baseline), new Scenario("Más rápida", faster)], 0, Spanish));
        Assert.Equal("Escenario;Réplicas;Medida;Media;Media ±;Diferencia con la base;Diferencia ±;Diferencia clara", lines[0]);
        Assert.Equal(1 + 2 * 6, lines.Length);
        Assert.Equal(["Salidas por hora", "En el sistema", "Espera media (s)", "Permanencia media (s)", "Utilización · m (%)", "Contenido medio · m"],
            lines[1..7].Select(line => line.Split(';')[2]));
        var baseOutputs = lines[1].Split(';');
        Assert.Equal(["Base", "3", "Salidas por hora", "12"], baseOutputs[..4]);
        Assert.Equal(["", "", ""], baseOutputs[5..]);
        var fasterOutputs = lines[7].Split(';');
        Assert.Equal(["Más rápida", "3", "Salidas por hora"], fasterOutputs[..3]);
        Assert.Equal(((28d / 3).ToString("G15", Spanish), "sí"), (fasterOutputs[5], fasterOutputs[7]));
        Assert.Equal(["0", "0", "no"], lines[8].Split(';')[5..]);
        Assert.Equal("sí", lines[11].Split(';')[7]);
    }

    [Fact]
    public async Task Exporting_writes_one_file_per_table_in_UTF8_with_BOM()
    {
        var experiment = await Run(Reference());
        var folder = Directory.CreateTempSubdirectory("simulador-csv");
        try
        {
            var written = ResultsCsv.Write(Path.Combine(folder.FullName, "resultados.csv"), experiment, [], [], 0, Spanish);
            Assert.Equal(["resultados-elementos.csv", "resultados-tipos.csv", "resultados-replicas.csv", "resultados-series.csv"],
                written.Select(path => Path.GetFileName(path)));
            var bytes = File.ReadAllBytes(written[0]);
            Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes[..3]);
            Assert.Equal(ResultsCsv.Elements(experiment, Spanish), Encoding.UTF8.GetString(bytes[3..]));

            var scenarios = new[] { new Scenario("Base", experiment), new Scenario("Escenario 2", experiment) };
            written = ResultsCsv.Write(Path.Combine(folder.FullName, "otra"), experiment, [], scenarios, 0, Spanish);
            Assert.Equal("otra-escenarios.csv", Path.GetFileName(written[^1]));
            Assert.Equal(5, written.Count);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
