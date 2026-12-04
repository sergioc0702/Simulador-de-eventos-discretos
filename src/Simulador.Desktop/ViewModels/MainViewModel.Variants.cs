using Simulador.Application;
using Simulador.Application.Execution;

namespace Simulador.Desktop.ViewModels;

internal sealed partial class MainViewModel
{
    private ModelVariantsViewModel? _modelVariants;
    private bool _batchRunning;
    public ModelVariantsViewModel ModelVariants => _modelVariants ??= new(this);
    public string PauseLabel => _batchRunning ? "Cancelar lote" : "Pausar";
    internal event Action? ScenariosRequested;

    internal async Task RunAllVariantsAsync()
    {
        if (IsBusy || !Prepare()) return;
        var project = Project;
        var newRows = Scenarios.NewRowsFor(project.Variants.Select(variant => variant.Name).Prepend(ModelScenario.BaseName));
        var freeRows = ScenariosViewModel.Limit - Scenarios.List.Count;
        if (newRows > freeRows)
        {
            Inform($"Ejecutar todas necesita {newRows} filas nuevas en Escenarios y quedan {freeRows}. Quita resultados o variantes.", error: true);
            return;
        }

        IsConnecting = false;
        DiscardRun();
        ShowMode(EditorMode.Run);
        using var cancellation = new CancellationTokenSource();
        _runCancellation = cancellation;
        _batchRunning = true;
        IsBusy = true;
        IsRunning = true;
        Raise(nameof(PauseLabel));
        Inform("Validando el modelo base y las variantes…");
        var progress = new Progress<BatchProgress>(item =>
        {
            if (ReferenceEquals(_runCancellation, cancellation))
                Inform($"Variante {item.Index} de {item.Count}: «{item.Name}»…");
        });
        try
        {
            var result = await VariantBatch.RunAsync(project, progress, cancellation.Token);
            _runCancellation = null;
            var recorded = 0;
            foreach (var item in result.Items)
                if (item.Result.Experiment is { Replications.Count: > 0 } experiment &&
                    Scenarios.RecordVariant(item.Name, experiment) is null) recorded++;
            if (result.Items.LastOrDefault() is { } last) ShowResult(last.Result);
            ShowMode(EditorMode.Analyze);
            ScenariosRequested?.Invoke();
            Inform(result.Status switch
            {
                BatchStatus.Completed => $"Lote terminado: {recorded} resultados en Escenarios.",
                BatchStatus.Cancelled => $"Lote cancelado: {recorded} resultados en Escenarios.",
                _ => $"Lote detenido: {result.Error}"
            }, result.Status == BatchStatus.Faulted);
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

    internal async Task RunVariantAsync(ModelScenario? variant)
    {
        if (IsBusy || !Prepare()) return;
        var name = variant?.Name ?? ModelScenario.BaseName;
        SimulationProject snapshot;
        try
        {
            snapshot = variant?.Materialize(Project) ?? Project with { Variants = [] };
            snapshot.Validate();
        }
        catch (ArgumentException error)
        {
            Inform($"No se puede ejecutar «{name}»: {error.Message}", error: true);
            return;
        }

        IsConnecting = false;
        DiscardRun();
        using var cancellation = new CancellationTokenSource();
        _runCancellation = cancellation;
        IsBusy = true;
        IsRunning = true;
        Inform($"Calculando «{name}»…");
        try
        {
            var result = await new ProjectRunner().RunAsync(snapshot, cancellation.Token);
            ShowMode(EditorMode.Analyze);
            ShowResult(result);
            if (result.Status == ExecutionStatus.Cancelled)
                Inform($"Corrida «{name}» cancelada. Se muestran las réplicas terminadas.");
            if (_finished is { } experiment)
            {
                var problem = Scenarios.RecordVariant(name, experiment);
                var outcome = result.Status == ExecutionStatus.Stalled ? "El modelo quedó estancado." : "Corrida finalizada.";
                Inform(problem is null ? $"«{name}». {outcome} Consulta la comparación en Escenarios."
                    : $"«{name}». {outcome} {problem}", error: result.Status == ExecutionStatus.Stalled);
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            Inform($"Corrida «{name}» cancelada.");
        }
        finally
        {
            _runCancellation = null;
            IsRunning = false;
            IsBusy = false;
            RaiseRun();
        }
    }
}
