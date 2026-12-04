using System.Globalization;
using Simulador.Application;
using Simulador.Application.Editing;

namespace Simulador.Desktop.ViewModels;

/// <summary>The three stages of work, each with its own screen: build the plant, run it, analyse the results.</summary>
public enum EditorMode { Build, Run, Analyze }

public sealed record ModeOption(EditorMode Mode, string Label);

internal sealed partial class MainViewModel
{
    private EditorMode _mode = EditorMode.Build;
    private string _cursorText = "", _positionX = "", _positionY = "";
    private bool _snapToGrid = true, _is3D;

    public IReadOnlyList<ModeOption> ModeOptions { get; } =
        [new(EditorMode.Build, "Construir"), new(EditorMode.Run, "Ejecutar"), new(EditorMode.Analyze, "Analizar")];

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
    public bool IsAnalyzeMode { get => _mode == EditorMode.Analyze; set { if (value) Mode = EditorMode.Analyze; } }

    private void ShowMode(EditorMode mode)
    {
        _mode = mode;
        RaiseMode();
    }

    /// <summary>The plant takes moves, additions and connections only in Construir and while nothing runs.</summary>
    public bool CanEditPlant => _mode == EditorMode.Build && !IsBusy;

    private void RaiseMode()
    {
        Raise(nameof(CanEditPlant)); Raise(nameof(Mode)); Raise(nameof(IsBuildMode)); Raise(nameof(IsRunMode)); Raise(nameof(IsAnalyzeMode));
    }

    /// <summary>Pointer position on the plant for the status bar.</summary>
    public string CursorText { get => _cursorText; private set => Set(ref _cursorText, value); }

    public void ShowPointer(NodePosition? position) => CursorText = position is { } p
        ? $"X {p.X.ToString("0.##", CultureInfo.CurrentCulture)} m · Y {p.Y.ToString("0.##", CultureInfo.CurrentCulture)} m" : "";

    /// <summary>
    /// The plant seen in 3D: to look and select. Moving, connecting and dropping elements are done in 2D;
    /// deleting, copying, pasting and undoing act on the selection as always.
    /// </summary>
    public bool Is3D
    {
        get => _is3D;
        set
        {
            if (!Set(ref _is3D, value)) return;
            if (value) IsConnecting = false;
            Raise(nameof(Is2D)); Raise(nameof(ViewLabel)); Raise(nameof(ViewHint));
            System.Windows.Input.CommandManager.InvalidateRequerySuggested();
            Inform(value ? "Vista 3D: arrastra para girar, con el botón derecho para desplazar y la rueda para acercar. Para mover o conectar, vuelve a 2D."
                : "Vista 2D: selecciona o arrastra un elemento. Arrastra el fondo para mover el plano.");
        }
    }
    public bool Is2D => !_is3D;
    public string ViewLabel => _is3D ? "Ver en 2D" : "Ver en 3D";
    public string ViewHint => _is3D ? "Arrastrar: girar · Botón derecho: mover · Rueda: zoom" : "Rueda: zoom";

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

    /// <summary>Every element on the plant, in model order, to select by name.</summary>
    public IReadOnlyList<PlantItem> PlantItems => Project.Network.Nodes
        .Select(node => new PlantItem(node.Id, NodeKinds.Of(node), NodeKinds.Name(NodeKinds.Of(node)))).ToArray();

    /// <summary>The list's selection follows the plant's primary selection; choosing a row selects that element.</summary>
    public string? ListSelection
    {
        get => _selectedId;
        set { if (value != _selectedId && !SelectNode(value)) Raise(nameof(ListSelection)); }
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
public sealed record PlantItem(string Id, Simulador.Model.FlowNodeKind Kind, string Role);
