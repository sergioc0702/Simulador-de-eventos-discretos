using System.Globalization;
using System.Net;
using Simulador.Application.Analysis;
using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class ResultsReportTests
{
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");
    private static readonly DateTimeOffset Date = new(2026, 12, 4, 9, 0, 0, TimeSpan.FromHours(-5));

    [Fact]
    public async Task IncludesTheRunSettingsResultsAndStandaloneCharts()
    {
        var project = Project();
        var result = await new ProjectRunner().RunAsync(project);
        var experiment = result.Experiment!;
        var report = ResultsReport.Build(project, result.Snapshot, experiment, Date, Spanish);
        var decoded = WebUtility.HtmlDecode(report);

        Assert.StartsWith("<!doctype html>", report);
        Assert.Contains("viernes, 4 de diciembre de 2026", decoded);
        Assert.Contains("Horizonte", decoded);
        Assert.Contains("25,5 s", decoded);
        Assert.Contains("Calentamiento", decoded);
        Assert.Contains("Semilla inicial", decoded);
        Assert.Contains("73", decoded);
        Assert.Contains("IC 95 %", decoded);
        Assert.Contains("0,25 ± 0 s", decoded);
        Assert.Contains("Tabla de elementos", decoded);
        Assert.Contains("Estados de máquinas", decoded);
        Assert.Contains("Series principales", decoded);
        Assert.True(report.Split("<svg", StringSplitOptions.None).Length >= 4);
        Assert.DoesNotContain("Comparación de escenarios", decoded);
        Assert.DoesNotContain("<script", report, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<link", report);
        Assert.DoesNotContain("src=", report);
    }

    [Fact]
    public async Task EscapesNamesAndUsesTheChosenComparison()
    {
        var project = Project();
        var result = await new ProjectRunner().RunAsync(project);
        var experiment = result.Experiment!;
        var comparison = new ReportComparison([new("Base & 1", experiment), new("<Variante \"rápida\">", experiment)],
            1, new ScenarioMeasure(ScenarioMeasureKind.WaitingTime), null);
        var report = ResultsReport.Build(project, result.Snapshot, experiment, Date, Spanish, comparison);

        Assert.Contains(WebUtility.HtmlEncode(project.Name), report);
        Assert.Contains(WebUtility.HtmlEncode("<máquina & \"Uno\">"), report);
        Assert.Contains(WebUtility.HtmlEncode("<Variante \"rápida\">"), report);
        Assert.DoesNotContain("<Variante", report);
        Assert.DoesNotContain("<máquina", report);
        var decoded = WebUtility.HtmlDecode(report);
        Assert.Contains("Comparación de escenarios", decoded);
        Assert.Contains("Referencia «<Variante \"rápida\">»", decoded);
        Assert.Contains("Espera media", decoded);
        Assert.Contains("Δ", decoded);
    }

    private static SimulationProject Project() => new("Ensayo <A & \"B\">", new NetworkDefinition(
        new SourceNodeDefinition("entrada", new SourceDefinition(0, 5, 5), RoutingDefinition.To("<máquina & \"Uno\">")),
        new ProcessorNodeDefinition("<máquina & \"Uno\">", new ProcessorDefinition(.25), RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida")), new RunSettings(25.5, Seed: 73) { WarmUp = 1, Replications = 3 });
}
