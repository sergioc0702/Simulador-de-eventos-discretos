using Simulador.Application.Execution;

namespace Simulador.Desktop.ViewModels;

internal sealed partial class MainViewModel
{
    /// <summary>
    /// Runs the optimizer on the current project, showing Ejecutar meanwhile («Cancelar lote» or F6 stops it and
    /// keeps what was tried), then returns to Construir and keeps the best and those that cannot be told from it in Escenarios.
    /// Returns null when it could not start; <paramref name="reportError"/> then has the reason.
    /// </summary>
    internal async Task<OptimizationResult?> OptimizeAsync(OptimizationRequest request, Action<string>? reportError = null)
    {
        if (IsBusy || !Prepare()) return null;
        var project = Project;
        try { Optimizer.Validate(project, request); }
        catch (ArgumentException error)
        {
            reportError?.Invoke(error.Message);
            Inform($"No se puede optimizar: {error.Message}", error: true);
            return null;
        }

        IsConnecting = false;
        // Ejecutar has «Cancelar lote» while the Construir panels are locked.
        ShowMode(EditorMode.Run);
        using var cancellation = new CancellationTokenSource();
        _runCancellation = cancellation;
        _batchRunning = true;
        IsBusy = true;
        IsRunning = true;
        Raise(nameof(PauseLabel));
        Inform("Optimizando…");
        var progress = new Progress<OptimizationProgress>(item =>
        {
            if (ReferenceEquals(_runCancellation, cancellation))
                Inform($"Combinación {item.Tried} de {item.Limit} como máximo: «{item.Name}»…");
        });
        try
        {
            var result = await Optimizer.RunAsync(project, request, progress, cancellation.Token);
            _runCancellation = null;
            ShowMode(EditorMode.Build);
            var selected = result.Selected;
            var recorded = selected.Count(trial => Scenarios.RecordVariant(trial.Name, trial.Experiment) is null);
            var kept = selected.Count == 0 ? "" : recorded == selected.Count
                ? $" {recorded} en Escenarios."
                : $" {recorded} de {selected.Count} en Escenarios: la comparación está llena.";
            Inform(result.Status switch
            {
                OptimizationStatus.Completed => $"Optimización terminada: {result.Trials.Count} combinaciones probadas.{kept}",
                OptimizationStatus.Cancelled => $"Optimización cancelada: {result.Trials.Count} combinaciones probadas.{kept}",
                _ => $"Optimización detenida: {result.Error}{kept}"
            }, result.Status == OptimizationStatus.Faulted || recorded < selected.Count);
            return result;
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
}
