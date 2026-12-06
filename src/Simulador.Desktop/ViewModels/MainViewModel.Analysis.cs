using System.Globalization;
using System.IO;
using Simulador.Application.Analysis;

namespace Simulador.Desktop.ViewModels;

/// <summary>Analizar: exporting the finished run and keeping it as a scenario.</summary>
internal sealed partial class MainViewModel
{
    public CourseChartsViewModel CourseCharts { get; } = new();

    private void Export()
    {
        if (_finished is not { } experiment) return;
        var path = _dialogs.Export();
        if (path is null) return;
        try
        {
            var written = ResultsCsv.Write(path, experiment, Project.Network.Types, Scenarios.List, Scenarios.BaseIndex, CultureInfo.CurrentCulture);
            Inform($"Resultados exportados: {string.Join(", ", written.Select(file => Path.GetFileName(file)))}, en {Path.GetDirectoryName(written[0])}.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Inform("No se pudo exportar: " + error.Message, error: true);
        }
    }

    private async Task ExportReportAsync()
    {
        if (_finished is null || _dialogs.Report() is not { } path) return;
        IsBusy = true;
        try
        {
            await WriteReportAsync(path);
            Inform($"Informe guardado en «{path}».");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Inform("No se pudo guardar el informe: " + error.Message, error: true);
        }
        finally { IsBusy = false; }
    }

    internal async Task WriteReportAsync(string path)
    {
        if (_finished is not { } experiment || Results.Snapshot is not { } snapshot)
            throw new InvalidOperationException("Termina una corrida antes de guardar el informe.");
        var project = Project;
        var comparison = new ReportComparison(Scenarios.List.ToArray(), Scenarios.BaseIndex, Scenarios.ChartMeasure, Scenarios.ElementMeasure);
        var culture = CultureInfo.CurrentCulture;
        var date = DateTimeOffset.Now;
        var recording = _session?.Recording;
        var html = await Task.Run(() => ResultsReport.Build(project, snapshot, experiment, date, culture, comparison, recording));
        var destination = Path.GetFullPath(path);
        var temporary = Path.Combine(Path.GetDirectoryName(destination)!, $".informe-{Guid.NewGuid():N}.tmp");
        try
        {
            await File.WriteAllTextAsync(temporary, html);
            File.Move(temporary, destination, overwrite: true);
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
    }

    private void SaveScenario()
    {
        if (_finished is not { } experiment) return;
        if (Scenarios.Save(experiment) is { } problem) { Inform(problem, error: true); return; }
        var saved = Scenarios.List[^1].Name;
        Inform(Scenarios.List.Count == 1
            ? $"Guardado «{saved}». Cambia el modelo, vuelve a ejecutar y guarda otro escenario para compararlos en la pestaña Escenarios."
            : $"Guardado «{saved}»: la pestaña Escenarios lo compara con la base.");
    }
}
