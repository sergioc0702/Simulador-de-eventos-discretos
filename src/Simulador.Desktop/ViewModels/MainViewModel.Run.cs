using System.Globalization;
using System.Windows.Media;
using System.Windows.Threading;
using Simulador.Application;
using Simulador.Model;
using Simulador.Application.Analysis;
using Simulador.Application.Editing;
using Simulador.Application.Execution;
using Simulador.Engine;

namespace Simulador.Desktop.ViewModels;

/// <summary>
/// Run control: Ejecutar starts or continues replication 1 while the plant refreshes, Pausar stops it
/// between two events, Paso executes one event and Reiniciar goes back to t = 0. Editing the model
/// discards the session, so the next run starts from zero.
/// </summary>
internal sealed partial class MainViewModel
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMilliseconds(200);
    private RunSession? _session;
    /// <summary>The experiment of the last run that reached the end (completed or stalled): what can be exported or kept as a scenario.</summary>
    private ExperimentResult? _finished;
    private CancellationTokenSource? _runCancellation;
    private SpeedOption _speed = Speeds[^2];
    private string _stopAt = "";
    private NetworkSnapshot? _plantSnapshot;
    private PlantMotion? _plantMotion;

    /// <summary>Simulated seconds per real second; «Máxima» refreshes every 200 ms, «sin gráficos» only when it stops.</summary>
    public IReadOnlyList<SpeedOption> SpeedOptions => Speeds;
    private static readonly SpeedOption[] Speeds =
    [
        new("1×", 1), new("2×", 2), new("5×", 5), new("10×", 10), new("30×", 30), new("100×", 100), new("1000×", 1000),
        new("Máxima", null), new("Máxima, sin gráficos", null, Pictures: false)
    ];

    /// <summary>Can change while running: the run continues from where it is at the new pace.</summary>
    public SpeedOption Speed
    {
        get => _speed;
        set
        {
            if (!Set(ref _speed, value ?? Speeds[^2])) return;
            if (_session is { } session) { session.Speed = _speed.Factor; session.Publishes = _speed.Pictures; }
        }
    }

    /// <summary>Simulated time at which the run pauses by itself; empty for none.</summary>
    public string StopAt { get => _stopAt; set => Set(ref _stopAt, value); }

    /// <summary>The plant's picture: every frame while running at a chosen speed (the tables refresh less often).</summary>
    public NetworkSnapshot? PlantSnapshot { get => _plantSnapshot; private set => Set(ref _plantSnapshot, value); }
    public PlantMotion? PlantMotion { get => _plantMotion; private set => Set(ref _plantMotion, value); }

    /// <summary>«Continuar» while a paused run of the current model waits.</summary>
    public string RunLabel => IsPaused ? "Continuar" : "Ejecutar";
    public bool IsPaused => _session is { State: RunSessionState.Paused } session && RunsSame(session.Project);
    private IReadOnlyList<KeyValuePair<string, double>> _pausedLabels = [];
    public IReadOnlyList<KeyValuePair<string, double>> PausedLabels => _pausedLabels;
    public bool HasPausedLabels => IsRunMode && _pausedLabels.Count > 0;

    private void RefreshPausedLabels()
    {
        var values = IsPaused && !IsRunning && _selectedIds.Count == 1
            ? PlantSnapshot?.Nodes.FirstOrDefault(node => node.Id == _selectedId).Labels : null;
        IReadOnlyList<KeyValuePair<string, double>> rows = values?.ToArray() ?? [];
        if (Set(ref _pausedLabels, rows, nameof(PausedLabels))) Raise(nameof(HasPausedLabels));
    }
    /// <summary>Simulated time against the horizon and events executed, or the last result's time.</summary>
    public string ClockText => _session is { } session
        ? $"{session.Project.Run.Calendar?.FormatRange(session.Horizon, session.Now) ?? ClockRange(session.Now, session.Horizon)} · " +
            $"{session.EventCount:N0} {(session.EventCount == 1 ? "evento" : "eventos")}"
        : Project.Run.Calendar is not null ? CalendarRange : Results.TimeText;
    public string WorkspaceClockText => _session is not null || Project.Run.Calendar is not null ? ClockText : $"t = {ClockValue(0)}";
    private string ClockValue(double time) => ClockAsDuration ? DurationDisplay.Clock(time)
        : ProjectUnit == DurationUnit.Seconds ? Seconds(time) + " s" : ProjectUnit.Display(time);
    private string ClockRange(double time, double end) => !ClockAsDuration && ProjectUnit == DurationUnit.Seconds
        ? $"t = {Seconds(time)} de {Seconds(end)} s" : $"t = {ClockValue(time)} de {ClockValue(end)}";
    public bool ShowStorageRunButton => IsRunMode && Inspector.IsStorage;
    public double RunProgress => _session?.Progress ?? 0;

    private async Task RunAsync() => await AdvanceAsync(step: false);
    private async Task StepAsync() => await AdvanceAsync(step: true);
    internal Task RunForCaptureAsync() => RunAsync();
    internal Task StepForCaptureAsync() => StepAsync();
    internal long RunEventCount => _session?.EventCount ?? 0;

    private async Task AdvanceAsync(bool step)
    {
        if (_learning && Project.Network.Nodes.Count == 0)
        {
            Inform("Agrega una entrada para crear las primeras piezas. Sigue los pasos de la guía.", true);
            return;
        }
        if (!Prepare()) return;
        double? stopAt;
        try { stopAt = string.IsNullOrWhiteSpace(StopAt) ? null : EditorNumber.Duration(StopAt, "Parar en"); }
        catch (ArgumentException error) { ShowError(error); return; }
        IsConnecting = false;
        ShowMode(EditorMode.Run);
        if (_session is not { CanAdvance: true } || !RunsSame(_session.Project)) StartSession();
        var session = _session!;
        try { Diagnostics.Configure(session); }
        catch (ArgumentException error) { ShowError(error); return; }
        CourseCharts.Clear();
        session.Speed = Speed.Factor;
        session.Publishes = Speed.Pictures;
        var fresh = session.State == RunSessionState.Ready;
        IsBusy = true;
        IsRunning = true;
        if (_welcome) CloseLesson(); else RefreshLesson();
        _runCancellation = new CancellationTokenSource();
        var cancellation = _runCancellation.Token;
        if (!step) Inform(fresh ? "Simulando… Pausar (F6) detiene la planta en un instante para mirarla." : "Continuando la corrida…");
        try
        {
            var advancing = step ? session.StepAsync() : session.RunAsync(cancellation, stopAt);
            // Use the latest complete picture at composition time. Hidden windows can still finish or pause.
            bool attached = false;
            void Render(object? sender, EventArgs args)
            {
                if (session.Publishes && session.Speed != null && !advancing.IsCompleted)
                    ShowPlant(session);
            }
            try
            {
                while (!advancing.IsCompleted)
                {
                    var paced = session.Speed != null && session.Publishes;
                    var useDisplay = paced && SynchronizationContext.Current is DispatcherSynchronizationContext;
                    if (useDisplay != attached)
                    {
                        if (useDisplay) CompositionTarget.Rendering += Render;
                        else CompositionTarget.Rendering -= Render;
                        attached = useDisplay;
                    }
                    if (await Task.WhenAny(advancing, Task.Delay(RefreshInterval)) == advancing) break;
                    if (session.Publishes) ShowSession(session);
                }
            }
            finally
            {
                if (attached) CompositionTarget.Rendering -= Render;
            }
            var stop = await advancing;
            RefreshDiagnostics();
            if (stop == RunStop.Paused)
            {
                ShowSession(session);
                await CourseCharts.SetRunAsync(session.Project, session.Latest, session.Recording, session.ObservedCosts, null);
                if (session.Diagnostics is { Breakpoint: not null } diagnostic)
                    Inform(RunDiagnosticsViewModel.Describe(diagnostic) + " Continúa (F5) o avanza un evento (F10).", diagnostic.EvaluationErrors.Count > 0);
                else Inform(step
                    ? $"Evento {session.EventCount:N0} ejecutado en t = {ClockValue(session.Now)}."
                    : cancellation.IsCancellationRequested
                        ? $"En pausa en t = {ClockValue(session.Now)}. Continuar (F5), Paso (F10) o Reiniciar."
                        : $"Parada en t = {ClockValue(session.Now)}, como pediste. Continuar (F5) sigue hasta el horizonte o la próxima parada.");
                return;
            }
            if (stop == RunStop.Finished && Project.Run.Replications > 1)
            {
                ShowSession(session);
                Inform($"Réplica 1 terminada; corriendo las otras {Project.Run.Replications - 1:N0}… Pausar las detiene.");
            }
            var result = await session.FinishAsync(cancellation);
            var recording = session.Recording;
            var states = result.Experiment is { RequestedReplications: 1 } experiment && recording is not null
                ? await Task.Run(() => MachineStates.From(experiment, recording, session.Project.Network)) : null;
            ShowResult(result, states);
            await CourseCharts.SetRunAsync(session.Project, session.Latest, session.Recording, session.ObservedCosts, result.Experiment?.Summary);
        }
        finally
        {
            _runCancellation.Dispose();
            _runCancellation = null;
            IsRunning = false;
            RefreshLesson();
            IsBusy = false;
            RaiseRun();
        }
    }

    /// <summary>
    /// Whether a session of <paramref name="project"/> still runs the current model. Moving elements
    /// keeps it unless transporters or walking operators use the distances (moving then discards the run).
    /// </summary>
    private bool RunsSame(Simulador.Application.SimulationProject project) => ReferenceEquals(project, Project)
        || (ReferenceEquals(project.Network, Project.Network) && project.Run == Project.Run
            && (ReferenceEquals(project.Layout, Project.Layout) || !Simulador.Application.PlantGeometry.UsesDistances(Project.Network)));

    private void StartSession()
    {
        CourseCharts.Clear();
        _session = new RunSession(Project);
        _finished = null;
        ShowSession(_session);
        RefreshDiagnostics();
    }

    private void Restart()
    {
        if (IsBusy || _session is null) return;
        ShowMode(EditorMode.Run);
        StartSession();
        RefreshLesson();
        Inform("Corrida reiniciada: la planta está en t = 0. Ejecutar (F5) o Paso (F10).");
    }

    /// <summary>The model or the run settings changed: what was shown no longer describes it.</summary>
    private void DiscardRun()
    {
        _session = null;
        RefreshIndicators();
        _finished = null;
        Diagnostics.ResetProject();
        Results.Clear();
        CourseCharts.Clear();
        PlantSnapshot = null;
        RefreshLesson();
        PlantMotion = null;
        RefreshLiveCharts();
        RaiseRun();
    }

    private void ShowSession(RunSession session)
    {
        Results.Catalog = Project.Network.Types;
        if (ShowDiagnostics) Diagnostics.Connections = session.Connections;
        Results.Show(session.Latest);
        Results.ShowSeries(session.Series, session.Project.Run.WarmUp);
        ShowPlant(session);
        RaiseRun();
        RefreshIndicators();
        RefreshLiveCharts();
    }

    private void ShowPlant(RunSession session)
    {
        // Read once: the snapshot and the motion of the same instant are published together.
        var (snapshot, motion) = session.Picture;
        PlantSnapshot = snapshot;
        PlantMotion = motion;
    }

    private void ShowResult(ExecutionResult result, IReadOnlyList<MachineStateRow>? states = null)
    {
        Results.Catalog = Project.Network.Types;
        Results.Show(result.Snapshot, result.Experiment, states);
        Results.ShowSeries(result.Experiment?.Series, result.Experiment?.WarmUp ?? 0);
        _finished = result.Status is ExecutionStatus.Completed or ExecutionStatus.Stalled ? result.Experiment : null;
        PlantSnapshot = result.Snapshot;
        RefreshIndicators();
        PlantMotion = _session?.Motion is { } motion && motion.Time == result.Snapshot.Time ? motion : null;
        RefreshLiveCharts();
        RaiseRun();
        Inform(result.Status switch
        {
            ExecutionStatus.Cancelled => "Réplicas detenidas. Se muestran las que terminaron; la planta muestra la réplica 1 al final.",
            ExecutionStatus.Stalled => "Modelo estancado. " + _session?.Connections.Detail + " Abre Diagnóstico → Conexiones.",
            ExecutionStatus.Faulted => "La corrida se detuvo: " + result.Error,
            _ when result.Experiment is { IsReplicated: true } experiment =>
                $"Experimento finalizado: {experiment.Replications.Count:N0} {(experiment.Replications.Count == 1 ? "réplica" : "réplicas")}. "
                + "Se muestran medias del periodo medido; la planta muestra la réplica 1 al final.",
            _ => "Simulación finalizada al horizonte indicado. Los resultados incluyen el trabajo pendiente."
        }, result.Status is ExecutionStatus.Stalled or ExecutionStatus.Faulted);
    }

    private void RaiseRun()
    {
        Raise(nameof(RunLabel)); Raise(nameof(IsPaused)); Raise(nameof(ClockText)); Raise(nameof(WorkspaceClockText)); Raise(nameof(RunProgress));
        Raise(nameof(CanInspectStorage));
        RefreshPausedLabels();
        System.Windows.Input.CommandManager.InvalidateRequerySuggested();
    }

    private static string Seconds(double value) => value.ToString(value >= 1000 ? "N0" : "0.##", CultureInfo.CurrentCulture);
}

/// <summary>One choice of the speed list: simulated seconds per real second, or null for as fast as possible.</summary>
public sealed record SpeedOption(string Label, double? Factor, bool Pictures = true);
