using Simulador.Application.Execution;

namespace Simulador.Desktop.ViewModels;

internal sealed partial class MainViewModel
{
    private SavedExperimentsViewModel? _savedExperiments;
    public SavedExperimentsViewModel SavedExperiments => _savedExperiments ??= new(this);

    internal bool SaveExperiment(string name)
    {
        if (IsBusy || !Prepare()) return false;
        var experiment = new SavedExperiment(name, Project);
        _editor.SaveExperiment(null, experiment);
        ExperimentsChanged();
        Inform($"Diseño «{experiment.Name}» guardado en el proyecto.");
        return true;
    }

    internal void RemoveExperiment(string name)
    {
        if (IsBusy) return;
        _editor.DeleteExperiment(name);
        ExperimentsChanged();
        Inform($"Experimento «{name}» eliminado. Puedes deshacer el cambio.");
    }

    internal async Task RunSavedExperimentAsync(SavedExperiment experiment)
    {
        if (IsBusy || !Project.Experiments.Contains(experiment)) return;
        using var cancellation = new CancellationTokenSource();
        _runCancellation = cancellation;
        _batchRunning = true;
        IsBusy = true;
        IsRunning = true;
        Raise(nameof(PauseLabel));
        Inform($"Ejecutando el diseño «{experiment.Name}»…");
        try
        {
            var result = await new ProjectRunner().RunAsync(experiment.Design, cancellation.Token);
            if (cancellation.IsCancellationRequested || result.Status == ExecutionStatus.Cancelled)
            {
                Inform($"Experimento «{experiment.Name}» cancelado. Se conservan las filas anteriores.");
                return;
            }
            if (result.Status == ExecutionStatus.Faulted)
            {
                Inform($"Experimento «{experiment.Name}» detenido. {result.Error}", error: true);
                return;
            }
            var updated = experiment.WithResult(result.Experiment!);
            _editor.SaveExperiment(experiment.Name, updated);
            ExperimentsChanged();
            _savedExperiments?.ShowDetails(updated, result);
            var stalled = result.Status == ExecutionStatus.Stalled ? " Hay réplicas con la planta estancada." : "";
            var count = updated.Results.Count == 1 ? "una réplica" : $"{updated.Results.Count:N0} réplicas";
            Inform($"«{experiment.Name}» terminó con {count}.{stalled}");
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            Inform($"Experimento «{experiment.Name}» cancelado. Se conservan las filas anteriores.");
        }
        finally
        {
            _runCancellation = null;
            _batchRunning = false;
            IsRunning = false;
            IsBusy = false;
            Raise(nameof(PauseLabel));
            RaiseRun();
        }
    }

    private void ExperimentsChanged()
    {
        _savedExperiments?.Refresh();
        Raise(nameof(Project));
        RefreshTitle();
    }
}
