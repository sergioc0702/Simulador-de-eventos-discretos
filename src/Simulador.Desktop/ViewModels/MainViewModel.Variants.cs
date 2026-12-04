using Simulador.Application;
using Simulador.Application.Execution;

namespace Simulador.Desktop.ViewModels;

internal sealed partial class MainViewModel
{
    private ModelVariantsViewModel? _modelVariants;
    public ModelVariantsViewModel ModelVariants => _modelVariants ??= new(this);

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
