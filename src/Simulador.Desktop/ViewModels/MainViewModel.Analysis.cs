using System.Globalization;
using System.IO;
using Simulador.Application.Analysis;

namespace Simulador.Desktop.ViewModels;

/// <summary>Analizar: exporting the finished run and keeping it as a scenario.</summary>
internal sealed partial class MainViewModel
{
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
