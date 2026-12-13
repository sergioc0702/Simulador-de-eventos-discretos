using System.IO;
using System.Windows.Input;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Desktop.Commands;
using Simulador.Infrastructure.Projects;

namespace Simulador.Desktop.ViewModels;

internal sealed partial class MainViewModel
{
    internal static string RecoveryFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Simulador", "Recuperacion");
    private bool _unsavedCopy;
    private string? _recoveryPath;
    private SimulationProject? _lastBackup;
    private Task _writing = Task.CompletedTask;
    private string _backupStatus = "Sin copia en esta sesión";
    public string BackupStatus { get => _backupStatus; private set => Set(ref _backupStatus, value); }
    public bool AutoSaveEnabled { get; set; } = true;

    public ICommand LineTemplate => Template("reference");
    public ICommand QueueTemplate => Template("ejemplo-cola-0");
    public ICommand TimeoutTemplate => Template("ejemplo-cola-5");
    public ICommand PeopleTemplate => Template("personas");
    public ICommand FluidTemplate => Template("fluidos");
    public ICommand HandlingTemplate => Template("manipulacion");
    public ICommand TeamTemplate => Template("prioridad-operarios");
    private ICommand Template(string id) => new AsyncCommand(() => LoadTemplateAsync(id), () => CanEditPlant, ShowError);
    public ICommand RecoverCommand => new AsyncCommand(async () =>
    {
        Directory.CreateDirectory(RecoveryFolder);
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            InitialDirectory = RecoveryFolder, Filter = "Copias de recuperación|*.sim.json",
            Title = "Recuperar como proyecto nuevo"
        };
        if (dialog.ShowDialog() == true) await RecoverAsync(dialog.FileName);
    }, () => CanEditPlant, ShowError);

    internal Task LoadTemplateAsync(string id) => LoadCopyAsync(async () =>
    {
        using var stream = typeof(MainViewModel).Assembly.GetManifestResourceStream($"Templates.{id}.sim.json")
            ?? throw new InvalidOperationException("No se encontró la plantilla.");
        return await new JsonProjectCodec().ReadAsync(stream);
    });

    internal Task RecoverAsync(string path) => LoadCopyAsync(() => _projects.OpenAsync(path));

    private async Task LoadCopyAsync(Func<Task<SimulationProject>> load)
    {
        if (!await ConfirmAbandonAsync()) return;
        IsBusy = true;
        try
        {
            var document = await Task.Run(async () => new EditorDocument(await load()));
            await EndRecoveryAsync();
            Adopt(document, null);
            _unsavedCopy = true;
            RefreshTitle();
            Inform("Copia abierta. Usa Guardar para elegir un archivo nuevo.");
        }
        finally { IsBusy = false; }
    }

    internal void CheckRecovery()
    {
        try
        {
            if (Directory.Exists(RecoveryFolder) && Directory.EnumerateFiles(RecoveryFolder, "*.sim.json").Any())
                Inform("Hay copias disponibles en Construir → Archivo → Recuperar copia.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            BackupStatus = "No se pudo consultar la carpeta de recuperación.";
        }
    }

    internal Task AutosaveAsync(string folder)
    {
        if (!AutoSaveEnabled || IsBusy || !_writing.IsCompleted) return _writing;
        if (!HasUnsavedChanges) return EndRecoveryAsync();
        if (ReferenceEquals(Project, _lastBackup) && !SettingsChanged && !Inspector.IsDirty) return Task.CompletedTask;
        return _writing = BackupAsync(folder);
    }

    private async Task BackupAsync(string folder)
    {
        try
        {
            var snapshot = Project;
            if (SettingsChanged || Inspector.IsDirty)
            {
                var draft = new EditorDocument(Project);
                if (Inspector.IsDirty && BuildInspectorNode() is { } node) draft.ReplaceNode(node);
                if (SettingsChanged)
                {
                    draft.SetProject(ProjectName, ReadProjectSettings());
                    draft.SetTypes(TypeCatalogText.Parse(ProductTypes));
                }
                snapshot = draft.Current;
            }
            _recoveryPath ??= Path.Combine(folder, $"Planta-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.sim.json");
            var path = _recoveryPath;
            await Task.Run(async () =>
            {
                Directory.CreateDirectory(folder);
                await _projects.SaveAsync(path, snapshot);
            });
            _lastBackup = snapshot;
            BackupStatus = $"Última copia a las {DateTime.Now:HH:mm:ss}";
        }
        catch (Exception error)
        {
            BackupStatus = "Copia pendiente · " + error.Message;
        }
    }

    internal async Task EndRecoveryAsync()
    {
        await _writing;
        try
        {
            if (_recoveryPath != null) File.Delete(_recoveryPath);
            BackupStatus = "Sin copia en esta sesión";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            BackupStatus = "No se pudo retirar la copia anterior.";
        }
        _recoveryPath = null;
        _lastBackup = null;
    }

    public ICommand AlignRow => Arrange(true, false);
    public ICommand AlignColumn => Arrange(false, false);
    public ICommand SpaceRow => Arrange(true, true);
    public ICommand SpaceColumn => Arrange(false, true);
    private ICommand Arrange(bool horizontal, bool distribute) => new RelayCommand(
        () => ArrangeSelection(horizontal, distribute), () => CanEditPlant && _selectedIds.Count >= (distribute ? 3 : 2));

    internal void ArrangeSelection(bool horizontal, bool distribute)
    {
        var positions = Project.Layout!.Positions;
        // Alignment changes the perpendicular coordinate, spacing changes the requested axis.
        bool changeX = horizontal == distribute;
        double Axis(string id) => changeX ? positions[id].X : positions[id].Y;
        var ids = _selectedIds.OrderBy(Axis).ThenBy(id => id, StringComparer.Ordinal).ToArray();
        if (ids.Length < (distribute ? 3 : 2)) return;
        var start = Axis(ids[0]);
        var step = (Axis(ids[^1]) - start) / (ids.Length - 1);
        var changes = new Dictionary<string, NodePosition>();
        for (int i = 0; i < ids.Length; i++)
        {
            if (distribute && (i == 0 || i == ids.Length - 1)) continue;
            var value = distribute ? start + i * step : start;
            var p = positions[ids[i]];
            changes[ids[i]] = changeX ? p with { X = value } : p with { Y = value };
        }
        MoveNodes(changes);
    }
}
