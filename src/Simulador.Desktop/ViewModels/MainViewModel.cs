using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Windows.Input;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Application.Execution;
using Simulador.Desktop.Commands;
using Simulador.Desktop.Services;
using Simulador.Engine;
using Simulador.Model;

namespace Simulador.Desktop.ViewModels;

internal sealed partial class MainViewModel : ObservableObject
{
    private readonly ProjectService _projects;
    private readonly IWindowDialogs _dialogs;
    private EditorDocument _editor;
    private string? _filePath;
    private string _status = "Selecciona un elemento para ver sus propiedades o ejecuta el ejemplo.";
    private bool _isError, _isBusy, _isRunning, _isConnecting;
    private string _projectName = "", _horizon = "40", _seed = "42", _warmUp = "0", _replications = "1", _productTypes = "";
    public MainViewModel(IWindowDialogs dialogs, ProjectService projects)
    {
        _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));
        _projects = projects ?? throw new ArgumentNullException(nameof(projects));
        _editor = new EditorDocument(ReferenceProject());
        TogglePinCommand = new RelayCommand(TogglePin, () => CanPin);
        ClearPinsCommand = new RelayCommand(() => CommitBoard(new(Project.Dashboard.Cards, [], Project.Dashboard.Tabs)), () => _pins.Count > 0);
        Diagnostics = new(this);
        PlantItems = new ReadOnlyObservableCollection<PlantItem>(_plantItems);
        RefreshPlantItems();
        Inspector.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName != nameof(Inspector.IsDirty)) return;
            if (Inspector.IsDirty) DiscardRun();
            RefreshTitle();
        };
        ResetProjectFields();
        NewCommand = new AsyncCommand(NewAsync, () => !IsBusy, ShowError);
        OpenCommand = new AsyncCommand(OpenAsync, () => !IsBusy, ShowError);
        SaveCommand = new AsyncCommand(() => SaveAsync(false), () => !IsBusy, ShowError);
        SaveAsCommand = new AsyncCommand(() => SaveAsync(true), () => !IsBusy, ShowError);
        RunCommand = new AsyncCommand(RunAsync, () => !IsBusy, ShowError);
        PauseCommand = new RelayCommand(() => _runCancellation?.Cancel(), () => IsRunning);
        StepCommand = new AsyncCommand(StepAsync, () => !IsBusy, ShowError);
        RestartCommand = new RelayCommand(Restart, () => !IsBusy && _session is not null);
        DeleteCommand = new RelayCommand(DeleteSelected, () => !IsBusy && SelectedNodeId is not null);
        CopyCommand = new RelayCommand(CopySelection, () => !IsBusy && SelectedNodeIds.Count > 0);
        PasteCommand = new RelayCommand(PasteSelection, () => !IsBusy && _clipboard is not null);
        SaveCellCommand = new AsyncCommand(SaveCellAsync, () => CanEditPlant && SelectedNodeIds.Count > 0, ShowError);
        InsertCellCommand = new AsyncCommand(InsertCellAsync, () => CanEditPlant, ShowError);
        SelectAllCommand = new RelayCommand(() => SetSelectedNodes(Project.Network.Nodes.Select(node => node.Id)), () => !IsBusy && Project.Network.Nodes.Count > 0);
        UndoCommand = new RelayCommand(() => RestoreHistory(redo: false), () => !IsBusy && (_editor.CanUndo || Inspector.IsDirty || SettingsChanged));
        RedoCommand = new RelayCommand(() => RestoreHistory(redo: true), () => !IsBusy && _editor.CanRedo);
        ApplyCommand = new RelayCommand(() => TryApplyInspector(), () => !IsBusy && Inspector.HasNode);
        ApplyProjectCommand = new RelayCommand(() => TryApplyProjectSettings(), () => !IsBusy && SettingsChanged);
        RemoveRouteCommand = new RelayCommand(Inspector.RemoveSelectedRoute, () => !IsBusy && Inspector.SelectedRoute is not null);
        SelectCommand = new RelayCommand(() => { IsConnecting = false; IsMove3D = false; }, () => !IsBusy);
        ConnectCommand = new RelayCommand(() => { if (TryApplyInspector()) IsConnecting = !IsConnecting; }, () => CanEditPlant);
        ToggleViewCommand = new RelayCommand(() => Is3D = !Is3D);
        FitCommand = new RelayCommand(() => FitRequested?.Invoke());
        ExportCommand = new RelayCommand(Export, () => !IsBusy && _finished is not null);
        ReportCommand = new AsyncCommand(ExportReportAsync, () => !IsBusy && _finished is not null, ShowError);
        SaveScenarioCommand = new RelayCommand(SaveScenario, () => !IsBusy && _finished is not null);
    }
    public InspectorViewModel Inspector { get; } = new();
    public SimulationProject Project => _editor.Current;
    public string Title => $"{Project.Name}{(HasUnsavedChanges ? " *" : "")} — SIMETRA Education";
    public bool HasUnsavedChanges => _unsavedCopy || _editor.IsDirty || Inspector.IsDirty || SettingsChanged;
    private DurationUnit _projectUnit;
    private bool _clockAsDuration;
    public IReadOnlyList<Choice<DurationUnit>> ProjectUnits { get; } =
        [new(DurationUnit.Seconds, "Segundos"), new(DurationUnit.Minutes, "Minutos"),
         new(DurationUnit.Hours, "Horas"), new(DurationUnit.Days, "Días")];
    public string StopAtLabel => $"Parar en ({ProjectUnit.Symbol()})";
    public DurationUnit ProjectUnit
    {
        get => _projectUnit;
        set
        {
            if (!Enum.IsDefined(value) || !Set(ref _projectUnit, value)) return;
            Inspector.UseProjectUnit(value);
            Raise(nameof(StopAtLabel));
            Results.Unit = value;
            RefreshTitle();
            RefreshTimeDisplay();
        }
    }
    public bool ClockAsDuration
    {
        get => _clockAsDuration;
        set { if (Set(ref _clockAsDuration, value)) { RefreshTitle(); RefreshTimeDisplay(); } }
    }

    private void RefreshTimeDisplay()
    {
        Raise(nameof(ClockText));
        Raise(nameof(WorkspaceClockText));
        RefreshIndicators();
    }

    private bool SettingsChanged => ProjectUnit != Project.Run.TimeUnit || ClockAsDuration != Project.Run.ClockAsDuration || ProjectName != Project.Name || Horizon != Project.Run.Horizon.ToString("G", CultureInfo.InvariantCulture) || Seed != Project.Run.Seed.ToString(CultureInfo.InvariantCulture)
        || WarmUp != Project.Run.WarmUp.ToString("G", CultureInfo.InvariantCulture) || Replications != Project.Run.Replications.ToString(CultureInfo.InvariantCulture)
        || ProductTypes != TypeCatalogText.Format(Project.Network.Types) || CalendarChanged;
    public string ProjectName { get => _projectName; set { if (Set(ref _projectName, value)) RefreshTitle(); } }
    public string Horizon { get => _horizon; set { if (Set(ref _horizon, value)) { DiscardRun(); RefreshTitle(); } } }
    public string Seed { get => _seed; set { if (Set(ref _seed, value)) { DiscardRun(); RefreshTitle(); } } }
    /// <summary>Seconds run before measuring.</summary>
    public string WarmUp { get => _warmUp; set { if (Set(ref _warmUp, value)) { DiscardRun(); RefreshTitle(); } } }
    public string Replications { get => _replications; set { if (Set(ref _replications, value)) { DiscardRun(); RefreshTitle(); } } }
    /// <summary>The product type catalog, one type per line: «1 Tornillo rojo prioridad 2».</summary>
    public string ProductTypes { get => _productTypes; set { if (Set(ref _productTypes, value)) { DiscardRun(); RefreshTitle(); } } }
    public string Status { get => _status; private set => Set(ref _status, value); }
    public bool IsError { get => _isError; private set => Set(ref _isError, value); }
    public bool IsBusy { get => _isBusy; private set { if (Set(ref _isBusy, value)) { Raise(nameof(IsEditable)); Raise(nameof(CanEditPlant)); Diagnostics.BusyChanged(); CommandManager.InvalidateRequerySuggested(); } } }
    public bool IsEditable => !IsBusy;
    public bool IsRunning { get => _isRunning; private set { if (Set(ref _isRunning, value)) CommandManager.InvalidateRequerySuggested(); } }
    public bool IsConnecting { get => _isConnecting; set { if (value) IsMove3D = false; if (Set(ref _isConnecting, value)) Inform(value ? "Conectar: elige primero el origen y luego el destino." : Is3D ? "Vista 3D · Arrastra el fondo para girar." : "Selecciona o arrastra un elemento. Arrastra el fondo para mover el plano."); } }
    public ResultsViewModel Results { get; } = new();
    public ScenariosViewModel Scenarios { get; } = new();
    public string ElementsText => $"{Project.Network.Nodes.Count} elementos · {Project.Network.Nodes.Sum(node => node.Routing.Routes.Count)} conexiones";
    public ICommand NewCommand { get; }
    public ICommand OpenCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand SaveAsCommand { get; }
    public ICommand RunCommand { get; }
    public ICommand PauseCommand { get; }
    public ICommand StepCommand { get; }
    public ICommand RestartCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand UndoCommand { get; }
    public ICommand RedoCommand { get; }
    public ICommand ApplyCommand { get; }
    public ICommand ApplyProjectCommand { get; }
    public ICommand RemoveRouteCommand { get; }
    public ICommand SelectCommand { get; }
    public ICommand ConnectCommand { get; }
    public ICommand FitCommand { get; }
    /// <summary>Between the 2D plan and the 3D view; the camera of each is kept while switching.</summary>
    public ICommand ToggleViewCommand { get; }
    public ICommand ExportCommand { get; }
    public ICommand ReportCommand { get; }
    public ICommand SaveScenarioCommand { get; }
    public event Action? FitRequested;

    public void Inform(string message, bool error = false) { Status = message; IsError = error; }
    public void ShowError(Exception error) => Inform(error is ArgumentException or ProjectFormatException or IOException or UnauthorizedAccessException
        ? error.Message : "No se pudo completar la operación: " + error.Message, true);
    private void RestoreHistory(bool redo)
    {
        if (IsBusy) return;
        // Validate every pending group before either can mutate the document or discard redo.
        try
        {
            if (Inspector.IsDirty) _ = BuildInspectorNode();
            _ = ReadProjectSettings();
            _ = TypeCatalogText.Parse(ProductTypes);
        }
        catch (ArgumentException error) { ShowError(error); return; }
        if (!TryApplyInspector() || !TryApplyProjectSettings()) return;
        var previous = Project;
        var restored = redo ? _editor.Redo() : _editor.Undo();
        if (!restored)
        {
            Inform(redo ? "No hay cambios para rehacer. Una edición nueva inicia otra secuencia." : "No hay cambios para deshacer.");
            return;
        }

        if (ReferenceEquals(previous.Network, Project.Network) && previous.Dashboard != Project.Dashboard)
        {
            BoardChanged();
            return;
        }
        IsConnecting = false;
        var existing = Project.Network.Nodes.Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        UpdateSelection(SelectedNodeIds.Where(existing.Contains), SelectedNodeId);
        ResetProjectFields();
        DocumentChanged();
        Inform(redo ? "Cambio rehecho." : "Cambio deshecho.");
    }

    private bool TryApplyProjectSettings()
    {
        try
        {
            var settings = ReadProjectSettings();
            var types = TypeCatalogText.Parse(ProductTypes);
            var before = Project;
            _editor.SetProject(ProjectName, settings);
            _editor.SetTypes(types);
            ResetProjectFields();
            if (!ReferenceEquals(before, Project)) DocumentChanged();
            return true;
        }
        catch (ArgumentException error) { ShowError(error); return false; }
    }

    private RunSettings ReadProjectSettings()
    {
        if (string.IsNullOrWhiteSpace(ProjectName)) throw new ArgumentException("Escribe un nombre para el proyecto.");
        var horizon = EditorNumber.Duration(Horizon, "Horizonte");
        var warmUp = EditorNumber.Duration(WarmUp, "Calentamiento");
        if (warmUp > 0 && warmUp >= horizon)
            throw new ArgumentException("Calentamiento: debe ser menor que el horizonte, o 0 para medir desde el inicio.");
        if (!int.TryParse((Replications ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var replications)
            || replications is < 1 or > RunSettings.MaxReplications)
            throw new ArgumentException($"Réplicas: escribe un entero entre 1 y {RunSettings.MaxReplications:N0}.");
        var settings = Project.Run with
        {
            Horizon = horizon, Seed = EditorNumber.Int(Seed, "Semilla"), WarmUp = warmUp, Replications = replications,
            TimeUnit = ProjectUnit, ClockAsDuration = ClockAsDuration, Calendar = ReadCalendar()
        };
        settings.Validate();
        return settings;
    }
    private bool Prepare()
    {
        if (!TryApplyInspector() || !TryApplyProjectSettings()) return false;
        var errors = _editor.Validate();
        if (errors.Count > 0)
        {
            var hint = ElementsWithoutDestination().FirstOrDefault() is { } id
                ? $"Usa Conectar. Selecciona «{id}» y después el destino. " : "";
            Inform(hint + string.Join("\n", errors.Take(3)), true);
            return false;
        }
        return true;
    }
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
            _unsavedCopy = false;
            await EndRecoveryAsync();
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
        if (_dialogs.Open() is { } path) await OpenProjectAsync(path);
    }

    internal async Task OpenStartupAsync(string path)
    {
        try
        {
            if (!path.EndsWith(".simetra", StringComparison.OrdinalIgnoreCase) &&
                !path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Elige un proyecto .simetra o .sim.json desde Archivo → Abrir.");
            if (await ConfirmAbandonAsync()) await OpenProjectAsync(System.IO.Path.GetFullPath(path));
        }
        catch (Exception error) { ShowError(error); }
    }

    private async Task OpenProjectAsync(string path)
    {
        IsBusy = true;
        Inform("Abriendo proyecto…");
        try
        {
            var project = await Task.Run(() => _projects.OpenAsync(path));
            var document = new EditorDocument(project);
            await EndRecoveryAsync();
            Adopt(document, path);
            Inform("Proyecto abierto. Cada ejecución comienza con una corrida nueva.");
        }
        finally { IsBusy = false; }
    }
    private async Task NewAsync()
    {
        if (await ConfirmAbandonAsync()) { await EndRecoveryAsync(); Adopt(EditorDocument.New(), null); Inform("Agrega una entrada, una cola, una máquina y una salida para comenzar."); }
    }
    public async Task<bool> ConfirmAbandonAsync()
    {
        if (IsBusy) { _runCancellation?.Cancel(); Inform("Espera a que termine la operación antes de cerrar o cambiar de proyecto."); return false; }
        if (!HasUnsavedChanges) return true;
        return _dialogs.Unsaved() switch { SaveChoice.Save => await SaveAsync(false), SaveChoice.Discard => true, _ => false };
    }
    /// <summary>Captures only: work on a project built in code, as if it had been opened.</summary>
    internal void AdoptForCapture(SimulationProject project) => Adopt(new EditorDocument(project), null);
    private void Adopt(EditorDocument editor, string? path)
    {
        IsConnecting = false;
        CloseLesson();
        _unsavedCopy = false;
        _editor = editor; _filePath = path; UpdateSelection([]); ResetProjectFields();
        // Scenarios compare variants of one plant: another project starts without them.
        Scenarios.Clear();
        _modelVariants?.Refresh(reset: true);
        _observations?.Refresh(reset: true);
        _savedExperiments?.Refresh(reset: true);
        DocumentChanged();
        _modelParameters?.ResetDraft();
        FitRequested?.Invoke();
    }
    private void DocumentChanged()
    {
        RefreshPlantItems();
        _modelParameters?.Refresh();
        _modelVariants?.Refresh();
        _observations?.Refresh();
        _savedExperiments?.Refresh();
        Raise(nameof(Project)); Raise(nameof(ElementsText)); RefreshTitle(); DiscardRun(); RefreshPosition();
        if (_welcome) CloseLesson();
    }
    private void ResetProjectFields()
    {
        ProjectUnit = Project.Run.TimeUnit;
        ClockAsDuration = Project.Run.ClockAsDuration;
        ProjectName = Project.Name;
        Horizon = Project.Run.Horizon.ToString("G", CultureInfo.InvariantCulture);
        Seed = Project.Run.Seed.ToString(CultureInfo.InvariantCulture);
        WarmUp = Project.Run.WarmUp.ToString("G", CultureInfo.InvariantCulture);
        Replications = Project.Run.Replications.ToString(CultureInfo.InvariantCulture);
        ProductTypes = TypeCatalogText.Format(Project.Network.Types);
        ResetCalendarFields();
        RefreshTitle();
    }
    private void RefreshTitle()
    {
        Raise(nameof(Title));
        Raise(nameof(HasUnsavedChanges));
        Raise(nameof(SaveText));
        CommandManager.InvalidateRequerySuggested();
    }
    private static SimulationProject ReferenceProject() => new("Línea de referencia", new NetworkDefinition(
        new SourceNodeDefinition("entrada", new SourceDefinition(0, 10, 4), RoutingDefinition.To("cola")),
        new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
        new ProcessorNodeDefinition("maquina", new ProcessorDefinition(4), RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida")), new RunSettings(40));
}

