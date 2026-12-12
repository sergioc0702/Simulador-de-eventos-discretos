using System.Collections.ObjectModel;
using System.Globalization;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Model;

namespace Simulador.Desktop.ViewModels;

/// <summary>The three stages of work, each with its own screen: build the plant, run it, analyse the results.</summary>
public enum EditorMode { Build, Run, Analyze }

public sealed record ModeOption(EditorMode Mode, string Label);

internal sealed partial class MainViewModel
{
    private EditorMode _mode = EditorMode.Build;
    private string _cursorText = "", _positionX = "", _positionY = "";
    private bool _snapToGrid = true, _is3D, _isMove3D;

    public IReadOnlyList<ModeOption> ModeOptions { get; } =
        [new(EditorMode.Build, "Construir"), new(EditorMode.Run, "Simulación"), new(EditorMode.Analyze, "Analizar")];

    /// <summary>Leaving Construir applies the inspector first; when that fails the mode stays and the error shows.</summary>
    public EditorMode Mode
    {
        get => _mode;
        set
        {
            if (value == _mode) return;
            if (_mode == EditorMode.Build && !IsBusy && !TryApplyInspector()) { RaiseMode(); return; }
            if (value != EditorMode.Build) IsConnecting = false;
            ShowMode(value);
        }
    }

    public bool IsBuildMode { get => _mode == EditorMode.Build; set { if (value) Mode = EditorMode.Build; } }
    public bool IsRunMode { get => _mode == EditorMode.Run; set { if (value) Mode = EditorMode.Run; } }
    public bool ShowHeaderFileActions => !IsBuildMode;
    public bool IsAnalyzeMode { get => _mode == EditorMode.Analyze; set { if (value) Mode = EditorMode.Analyze; } }

    private void ShowMode(EditorMode mode)
    {
        _mode = mode;
        if (mode != EditorMode.Build) IsMove3D = false;
        RaiseMode();
    }

    /// <summary>The plant takes moves, additions and connections only in Construir and while nothing runs.</summary>
    public bool CanEditPlant => _mode == EditorMode.Build && !IsBusy;

    private void RaiseMode()
    {
        Raise(nameof(CanEditPlant)); Raise(nameof(Mode)); Raise(nameof(IsBuildMode)); Raise(nameof(IsRunMode)); Raise(nameof(IsAnalyzeMode)); Raise(nameof(ShowHeaderFileActions)); Raise(nameof(HasPausedLabels));
        Raise(nameof(CanInspectStorage)); Raise(nameof(ShowStorageRunButton));
        RefreshIndicators();
        RefreshLiveChartsVisibility();
        RefreshDiagnosticsVisibility();
    }

    /// <summary>Pointer position on the plant for the status bar.</summary>
    public string CursorText { get => _cursorText; private set => Set(ref _cursorText, value); }

    public void ShowPointer(NodePosition? position) => CursorText = position is { } p
        ? $"X {p.X.ToString("0.##", CultureInfo.CurrentCulture)} m · Y {p.Y.ToString("0.##", CultureInfo.CurrentCulture)} m" : "";

    /// <summary>
    /// Both views share the project's placement data and edit history.
    /// </summary>
    public bool Is3D
    {
        get => _is3D;
        set
        {
            if (!Set(ref _is3D, value)) return;
            if (value) IsConnecting = false;
            else IsMove3D = false;
            Raise(nameof(Is2D)); Raise(nameof(ViewLabel)); Raise(nameof(ViewHint));
            System.Windows.Input.CommandManager.InvalidateRequerySuggested();
            Inform(value ? "Vista 3D: arrastra para girar. En Construir, activa Mover 3D para cambiar la posición de un elemento."
                : "Vista 2D: selecciona o arrastra un elemento. Arrastra el fondo para mover el plano.");
        }
    }
    public bool Is2D => !_is3D;
    public string ViewLabel => _is3D ? "Ver en 2D" : "Ver en 3D";
    public string ViewHint => _is3D
        ? IsMove3D ? "Arrastra un objeto · Escape cancela" : "Arrastrar: girar · Botón derecho: desplazar · Rueda: zoom"
        : "Rueda: zoom";

    public bool IsMove3D
    {
        get => _isMove3D;
        set
        {
            if (value && (!Is3D || !CanEditPlant)) return;
            if (!Set(ref _isMove3D, value)) return;
            Raise(nameof(ViewHint));
            if (value) Inform("Mover 3D: arrastra un elemento y suéltalo en su nueva posición. Escape cancela.");
            else if (Is3D && IsBuildMode) Inform("Vista 3D: arrastra para girar y usa la rueda para cambiar el zoom.");
        }
    }

    /// <summary>Moves on the plant land on the half-metre grid.</summary>
    public bool SnapToGrid { get => _snapToGrid; set => Set(ref _snapToGrid, value); }

    /// <summary>One element is selected, so its centre can be typed in metres.</summary>
    public bool HasPosition => _selectedIds.Count == 1 && _selectedId is not null && Project.Layout?.Positions.ContainsKey(_selectedId) == true;
    public string PositionX { get => _positionX; set => SetPosition(value, null); }
    public string PositionY { get => _positionY; set => SetPosition(null, value); }

    private void SetPosition(string? x, string? y)
    {
        if (!HasPosition) return;
        var current = Project.Layout!.Positions[_selectedId!];
        try
        {
            var target = new NodePosition(x is null ? current.X : EditorNumber.Time(x, "X"), y is null ? current.Y : EditorNumber.Time(y, "Y"));
            if (target.X > NodePosition.MaxCoordinate || target.Y > NodePosition.MaxCoordinate)
                throw new ArgumentException($"Posición: cada coordenada debe estar entre 0 y {NodePosition.MaxCoordinate:N0} m.");
            if (target != current) MoveNode(_selectedId!, target);
        }
        catch (ArgumentException error) { ShowError(error); }
        RefreshPosition();
    }

    private readonly ObservableCollection<PlantItem> _plantItems = [];
    private bool _updatingPlantItems;

    /// <summary>Every element on the plant, in model order, to select by name.</summary>
    public IReadOnlyList<PlantItem> PlantItems { get; }

    private void RefreshPlantItems()
    {
        var nodes = Project.Network.Nodes;
        var first = 0;
        while (first < nodes.Count && first < _plantItems.Count && Matches(_plantItems[first], nodes[first])) first++;
        if (first == nodes.Count && first == _plantItems.Count) return;

        _updatingPlantItems = true;
        try
        {
            // WPF keeps its rows for property and connection edits. A structural edit updates only affected rows.
            if (first < _plantItems.Count)
            {
                var remaining = nodes.Skip(first).ToDictionary(node => node.Id, StringComparer.Ordinal);
                for (var i = _plantItems.Count - 1; i >= first; i--)
                    if (!remaining.TryGetValue(_plantItems[i].Id, out var node) || !Matches(_plantItems[i], node))
                        _plantItems.RemoveAt(i);
            }
            for (var i = first; i < nodes.Count; i++)
            {
                var node = nodes[i];
                if (i < _plantItems.Count && Matches(_plantItems[i], node)) continue;
                var previous = i + 1;
                while (previous < _plantItems.Count && !Matches(_plantItems[previous], node)) previous++;
                if (previous < _plantItems.Count) _plantItems.Move(previous, i);
                else
                {
                    var kind = NodeKinds.Of(node);
                    _plantItems.Insert(i, new PlantItem(node.Id, kind, NodeKinds.Name(kind)));
                }
            }
        }
        finally { _updatingPlantItems = false; }

        static bool Matches(PlantItem row, FlowNodeDefinition node) => row.Id == node.Id && row.Kind == NodeKinds.Of(node);
    }

    /// <summary>The list's selection follows the plant's primary selection; choosing a row selects that element.</summary>
    public string? ListSelection
    {
        get => _selectedId;
        set { if (!_updatingPlantItems && value != _selectedId && !SelectNode(value)) Raise(nameof(ListSelection)); }
    }

    /// <summary>Under the project name: whether there is something to save, and how big the plant is.</summary>
    public string SaveText => $"{(HasUnsavedChanges ? "Sin guardar" : "Guardado")} · {Project.Network.Nodes.Count:N0} {(Project.Network.Nodes.Count == 1 ? "elemento" : "elementos")}";

    private void RefreshPosition()
    {
        var position = HasPosition ? Project.Layout!.Positions[_selectedId!] : (NodePosition?)null;
        _positionX = position?.X.ToString("G", CultureInfo.InvariantCulture) ?? "";
        _positionY = position?.Y.ToString("G", CultureInfo.InvariantCulture) ?? "";
        Raise(nameof(HasPosition)); Raise(nameof(PositionX)); Raise(nameof(PositionY)); Raise(nameof(ListSelection));
    }
}

/// <summary>One row of the «En la planta» list.</summary>
public sealed record PlantItem(string Id, FlowNodeKind Kind, string Role);
