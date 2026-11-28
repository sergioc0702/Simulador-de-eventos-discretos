using System.Globalization;
using System.IO;
using System.Windows.Input;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Application.Execution;
using Simulador.Desktop.Commands;
using Simulador.Desktop.Services;
using Simulador.Engine;
using Simulador.Infrastructure.Projects;
using Simulador.Model;

namespace Simulador.Desktop.ViewModels;

internal sealed class MainViewModel : ObservableObject
{
    private readonly ProjectService _projects = new(new JsonProjectStore());
    private readonly ProjectRunner _runner = new();
    private readonly IWindowDialogs _dialogs;
    private EditorDocument _editor;
    private string? _filePath;
    private string? _selectedId;
    private string _status = "Selecciona un elemento para ver sus propiedades o ejecuta el ejemplo.";
    private bool _isError, _isBusy, _isRunning, _isConnecting;
    private string _projectName = "", _horizon = "40", _seed = "42";
    private NetworkSnapshot? _result;
    private CancellationTokenSource? _runCancellation;
    public MainViewModel(IWindowDialogs dialogs)
    {
        _dialogs = dialogs;
        _editor = new EditorDocument(ReferenceProject());
        Inspector.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName != nameof(Inspector.IsDirty)) return;
            if (Inspector.IsDirty) ClearResult();
            RefreshTitle();
        };
        ResetProjectFields();
        NewCommand = new AsyncCommand(NewAsync, () => !IsBusy, ShowError);
        OpenCommand = new AsyncCommand(OpenAsync, () => !IsBusy, ShowError);
        SaveCommand = new AsyncCommand(() => SaveAsync(false), () => !IsBusy, ShowError);
        SaveAsCommand = new AsyncCommand(() => SaveAsync(true), () => !IsBusy, ShowError);
        RunCommand = new AsyncCommand(RunAsync, () => !IsBusy, ShowError);
        StopCommand = new RelayCommand(() => _runCancellation?.Cancel(), () => IsRunning);
        DeleteCommand = new RelayCommand(DeleteSelected, () => !IsBusy && SelectedNodeId is not null);
        UndoCommand = new RelayCommand(() => RestoreHistory(redo: false), () => !IsBusy && (_editor.CanUndo || Inspector.IsDirty || SettingsChanged));
        RedoCommand = new RelayCommand(() => RestoreHistory(redo: true), () => !IsBusy && _editor.CanRedo);
        ApplyCommand = new RelayCommand(() => TryApplyInspector(), () => !IsBusy && Inspector.HasNode);
        ApplyProjectCommand = new RelayCommand(() => TryApplyProjectSettings(), () => !IsBusy && SettingsChanged);
        RemoveRouteCommand = new RelayCommand(Inspector.RemoveSelectedRoute, () => !IsBusy && Inspector.SelectedRoute is not null);
        SelectCommand = new RelayCommand(() => IsConnecting = false, () => !IsBusy);
        ConnectCommand = new RelayCommand(() => { if (TryApplyInspector()) IsConnecting = !IsConnecting; }, () => !IsBusy);
        FitCommand = new RelayCommand(() => FitRequested?.Invoke());
    }
    public InspectorViewModel Inspector { get; } = new();
    public SimulationProject Project => _editor.Current;
    public string? SelectedNodeId { get => _selectedId; private set => Set(ref _selectedId, value); }
    public string Title => $"{Project.Name}{(HasUnsavedChanges ? " *" : "")} — Simulador";
    public bool HasUnsavedChanges => _editor.IsDirty || Inspector.IsDirty || SettingsChanged;
    private bool SettingsChanged => ProjectName != Project.Name || Horizon != Project.Run.Horizon.ToString("G", CultureInfo.InvariantCulture) || Seed != Project.Run.Seed.ToString(CultureInfo.InvariantCulture);
    public string ProjectName { get => _projectName; set { if (Set(ref _projectName, value)) RefreshTitle(); } }
    public string Horizon { get => _horizon; set { if (Set(ref _horizon, value)) { ClearResult(); RefreshTitle(); } } }
    public string Seed { get => _seed; set { if (Set(ref _seed, value)) { ClearResult(); RefreshTitle(); } } }
    public string Status { get => _status; private set => Set(ref _status, value); }
    public bool IsError { get => _isError; private set => Set(ref _isError, value); }
    public bool IsBusy { get => _isBusy; private set { if (Set(ref _isBusy, value)) { Raise(nameof(IsEditable)); CommandManager.InvalidateRequerySuggested(); } } }
    public bool IsEditable => !IsBusy;
    public bool IsRunning { get => _isRunning; private set { if (Set(ref _isRunning, value)) CommandManager.InvalidateRequerySuggested(); } }
    public bool IsConnecting { get => _isConnecting; set { if (Set(ref _isConnecting, value)) Inform(value ? "Conectar: elige primero el origen y luego el destino." : "Selecciona o arrastra un elemento. Arrastra el fondo para mover el plano."); } }
    public NetworkSnapshot? Result => _result;
    public IReadOnlyList<ResultRow> Rows { get; private set; } = [];
    public string ElementsText => $"{Project.Network.Nodes.Count} elementos · {Project.Network.Nodes.Sum(node => node.Routing.Routes.Count)} conexiones";
    public string OutputsText => _result?.CompletedCount.ToString("N0") ?? "—";
    public string WipText => _result?.Statistics.WorkInProcess.ToString("N0") ?? "—";
    public string WaitText => _result is null || !_result.Statistics.IsValid ? "—" : Number(_result.Statistics.MeanCompletedWaitingTime) + " s";
    public string ResidenceText => _result is null || !_result.Statistics.IsValid ? "—" : Number(_result.Statistics.MeanCompletedTimeInSystem) + " s";
    public string TimeText => _result is null ? "Sin ejecutar" : $"Tiempo simulado: {Number(_result.Time)} s";
    public ICommand NewCommand { get; }
    public ICommand OpenCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand SaveAsCommand { get; }
    public ICommand RunCommand { get; }
    public ICommand StopCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand UndoCommand { get; }
    public ICommand RedoCommand { get; }
    public ICommand ApplyCommand { get; }
    public ICommand ApplyProjectCommand { get; }
    public ICommand RemoveRouteCommand { get; }
    public ICommand SelectCommand { get; }
    public ICommand ConnectCommand { get; }
    public ICommand FitCommand { get; }
    public event Action? FitRequested;

    public void Inform(string message, bool error = false) { Status = message; IsError = error; }
    public void ShowError(Exception error) => Inform(error is ArgumentException or ProjectFormatException or IOException or UnauthorizedAccessException
        ? error.Message : "No se pudo completar la operación: " + error.Message, true);
    public bool SelectNode(string? id)
    {
        if (IsBusy) return false;
        if (id == SelectedNodeId) return true;
        if (!TryApplyInspector()) return false;
        SelectedNodeId = id;
        Inspector.Load(Project.Network.Nodes.FirstOrDefault(node => node.Id == id));
        RefreshTitle();
        return true;
    }
    public void AddNode(FlowNodeKind kind, NodePosition position)
    {
        if (IsBusy || !TryApplyInspector()) return;
        try
        {
            var id = _editor.AddNode(kind, position);
            DocumentChanged();
            SelectedNodeId = id;
            Inspector.Load(Project.Network.Nodes.First(node => node.Id == id));
            Inform("Elemento agregado. Conéctalo y ajusta sus propiedades.");
        }
        catch (ArgumentException error) { ShowError(error); }
    }
    public void MoveNode(string id, NodePosition position)
    {
        if (IsBusy) return;
        try { var before = Project; _editor.MoveNode(id, position); if (!ReferenceEquals(before, Project)) { Raise(nameof(Project)); RefreshTitle(); } }
        catch (ArgumentException error) { ShowError(error); }
    }
    public void Connect(string source, string target)
    {
        if (IsBusy || !TryApplyInspector()) return;
        try
        {
            _editor.Connect(source, target);
            DocumentChanged();
            Inspector.Load(Project.Network.Nodes.FirstOrDefault(node => node.Id == SelectedNodeId));
            Inform("Conexión creada. Con varias salidas, la regla inicial es alternancia.");
        }
        catch (ArgumentException error) { ShowError(error); }
    }
    private void DeleteSelected()
    {
        if (SelectedNodeId is not { } id || !TryApplyInspector()) return;
        _editor.RemoveNode(id);
        SelectedNodeId = null;
        Inspector.Load(null);
        DocumentChanged();
        Inform("Elemento y conexiones asociadas eliminados.");
    }
    private bool TryApplyInspector()
    {
        if (!Inspector.IsDirty) return true;
        try
        {
            var node = BuildInspectorNode();
            if (node is not null)
            {
                var before = Project;
                _editor.ReplaceNode(node);
                if (!ReferenceEquals(before, Project)) DocumentChanged();
                Inspector.Load(node);
            }
            RefreshTitle();
            return true;
        }
        catch (ArgumentException error) { ShowError(error); return false; }
    }
    private void RestoreHistory(bool redo)
    {
        if (IsBusy) return;
        // Validate every pending group before either can mutate the document or discard redo.
        try
        {
            if (Inspector.IsDirty) _ = BuildInspectorNode();
            _ = ReadProjectSettings();
        }
        catch (ArgumentException error) { ShowError(error); return; }
        if (!TryApplyInspector() || !TryApplyProjectSettings()) return;
        var restored = redo ? _editor.Redo() : _editor.Undo();
        if (!restored)
        {
            Inform(redo ? "No hay cambios para rehacer. Una edición nueva inicia otra secuencia." : "No hay cambios para deshacer.");
            return;
        }

        IsConnecting = false;
        if (!Project.Network.Nodes.Any(node => node.Id == SelectedNodeId)) SelectedNodeId = null;
        Inspector.Load(Project.Network.Nodes.FirstOrDefault(node => node.Id == SelectedNodeId));
        ResetProjectFields();
        DocumentChanged();
        Inform(redo ? "Cambio rehecho." : "Cambio deshecho.");
    }

    private bool TryApplyProjectSettings()
    {
        try
        {
            var settings = ReadProjectSettings();
            var before = Project;
            _editor.SetProject(ProjectName, settings);
            ResetProjectFields();
            if (!ReferenceEquals(before, Project)) DocumentChanged();
            return true;
        }
        catch (ArgumentException error) { ShowError(error); return false; }
    }

    private FlowNodeDefinition? BuildInspectorNode()
    {
        var node = Inspector.Build();
        if (node is not null && node.Routing.Rule == RoutingRule.ShortestQueue && node.Routing.Routes.Any(route => Project.Network.Nodes.First(target => target.Id == route.TargetId) is not QueueNodeDefinition))
            throw new ArgumentException("La regla de cola más corta necesita solo colas como destino.");
        return node;
    }

    private RunSettings ReadProjectSettings()
    {
        if (string.IsNullOrWhiteSpace(ProjectName)) throw new ArgumentException("Escribe un nombre para el proyecto.");
        var settings = Project.Run with { Horizon = EditorNumber.Time(Horizon, "Horizonte"), Seed = EditorNumber.Int(Seed, "Semilla") };
        settings.Validate();
        return settings;
    }
    private bool Prepare()
    {
        if (!TryApplyInspector() || !TryApplyProjectSettings()) return false;
        var errors = _editor.Validate();
        if (errors.Count > 0) { Inform(string.Join("\n", errors.Take(3)), true); return false; }
        return true;
    }
    private async Task RunAsync()
    {
        if (!Prepare()) return;
        IsConnecting = false;
        ClearResult();
        IsBusy = true;
        IsRunning = true;
        _runCancellation = new CancellationTokenSource();
        Inform("Simulando en segundo plano… Puedes detener la corrida.");
        try
        {
            var result = await _runner.RunAsync(Project, _runCancellation.Token);
            SetResult(result.Snapshot);
            Inform(result.Status switch
            {
                ExecutionStatus.Cancelled => "Corrida detenida. Se muestran los resultados parciales.",
                ExecutionStatus.Stalled => "Modelo estancado: quedan entidades sin eventos futuros. Revisa las conexiones y capacidades.",
                ExecutionStatus.Faulted => "La corrida se detuvo: " + result.Error,
                _ => "Simulación finalizada al horizonte indicado. Los resultados incluyen el trabajo pendiente."
            }, result.Status is ExecutionStatus.Stalled or ExecutionStatus.Faulted);
        }
        catch (OperationCanceledException) { Inform("Corrida detenida antes de iniciar."); }
        finally { _runCancellation.Dispose(); _runCancellation = null; IsRunning = false; IsBusy = false; }
    }
    internal Task RunForCaptureAsync() => RunAsync();
    private async Task<bool> SaveAsync(bool saveAs)
    {
        if (!Prepare()) return false;
        var path = saveAs || _filePath is null ? _dialogs.Save(_filePath) : _filePath;
        if (path is null) return false;
        var snapshot = Project;
        IsBusy = true;
        Inform("Guardando proyecto…");
        try
        {
            await Task.Run(() => _projects.SaveAsync(path, snapshot));
            _filePath = path;
            _editor.MarkSaved(snapshot);
            RefreshTitle();
            Inform("Proyecto guardado: " + System.IO.Path.GetFileName(path));
            return true;
        }
        catch (Exception error) { ShowError(error); return false; }
        finally { IsBusy = false; }
    }
    private async Task OpenAsync()
    {
        if (!await ConfirmAbandonAsync()) return;
        var path = _dialogs.Open();
        if (path is null) return;
        IsBusy = true;
        Inform("Abriendo proyecto…");
        try
        {
            var project = await Task.Run(() => _projects.OpenAsync(path));
            Adopt(new EditorDocument(project), path);
            Inform("Proyecto abierto. Cada ejecución comienza con una corrida nueva.");
        }
        finally { IsBusy = false; }
    }
    private async Task NewAsync()
    {
        if (await ConfirmAbandonAsync()) { Adopt(EditorDocument.New(), null); Inform("Agrega una entrada, una cola, una máquina y una salida para comenzar."); }
    }
    public async Task<bool> ConfirmAbandonAsync()
    {
        if (IsBusy) { _runCancellation?.Cancel(); Inform("Espera a que termine la operación antes de cerrar o cambiar de proyecto."); return false; }
        if (!HasUnsavedChanges) return true;
        return _dialogs.Unsaved() switch { SaveChoice.Save => await SaveAsync(false), SaveChoice.Discard => true, _ => false };
    }
    private void Adopt(EditorDocument editor, string? path)
    {
        IsConnecting = false;
        _editor = editor; _filePath = path; SelectedNodeId = null; Inspector.Load(null); ResetProjectFields();
        DocumentChanged();
        FitRequested?.Invoke();
    }
    private void DocumentChanged()
    {
        Raise(nameof(Project)); Raise(nameof(ElementsText)); RefreshTitle(); SetResult(null);
    }
    private void ResetProjectFields()
    {
        ProjectName = Project.Name;
        Horizon = Project.Run.Horizon.ToString("G", CultureInfo.InvariantCulture);
        Seed = Project.Run.Seed.ToString(CultureInfo.InvariantCulture);
        RefreshTitle();
    }
    private void RefreshTitle()
    {
        Raise(nameof(Title));
        Raise(nameof(HasUnsavedChanges));
        CommandManager.InvalidateRequerySuggested();
    }
    private void ClearResult() { if (_result is not null) SetResult(null); }
    private void SetResult(NetworkSnapshot? result)
    {
        _result = result;
        Rows = result?.Nodes.Select(node => new ResultRow(node.Id, node.IsBlocked ? "Bloqueado" : node.IsProcessing ? "Procesando" : node.Content > 0 ? "En espera" : "Libre",
            node.Content, node.Kind == FlowNodeKind.Sink ? node.ReceivedCount : node.DepartedCount,
            result.Statistics.IsValid ? Number(node.MeanContent) : "—", result.Statistics.IsValid && node.Kind == FlowNodeKind.Processor ? node.Utilization.ToString("P1") : "—")).ToArray() ?? [];
        foreach (var name in new[] { nameof(Result), nameof(Rows), nameof(OutputsText), nameof(WipText), nameof(WaitText), nameof(ResidenceText), nameof(TimeText) }) Raise(name);
    }
    private static string Number(double value) => double.IsFinite(value) ? value.ToString("G5", CultureInfo.CurrentCulture) : "Fuera de rango";
    private static SimulationProject ReferenceProject() => new("Línea de referencia", new NetworkDefinition(
        new SourceNodeDefinition("entrada", new SourceDefinition(0, 10, 4), RoutingDefinition.To("cola")),
        new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
        new ProcessorNodeDefinition("maquina", new ProcessorDefinition(4), RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida")), new RunSettings(40));
}

internal sealed record ResultRow(string Element, string State, int Content, long Outputs, string MeanContent, string Utilization);
