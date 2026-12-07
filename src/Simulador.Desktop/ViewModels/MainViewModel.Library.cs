using System.IO;
using System.Windows.Input;
using Simulador.Application;
using Simulador.Infrastructure.Projects;

namespace Simulador.Desktop.ViewModels;

internal sealed partial class MainViewModel
{
    private readonly JsonLibraryStore _library = new();
    public ICommand SaveCellCommand { get; }
    public ICommand InsertCellCommand { get; }

    internal async Task SaveCellAsync()
    {
        if (!CanEditPlant || SelectedNodeIds.Count == 0 || !TryApplyInspector()) return;
        var path = _dialogs.SaveCell();
        if (path is null) return;
        var fragment = _editor.CopyNodes(SelectedNodeIds);
        IsBusy = true;
        try
        {
            await Task.Run(() => _library.SaveAsync(path, fragment));
            Inform($"Celda guardada en {Path.GetFileName(path)}.");
        }
        finally { IsBusy = false; }
    }

    internal async Task InsertCellAsync()
    {
        if (!CanEditPlant || !TryApplyInspector()) return;
        var path = _dialogs.OpenCell();
        if (path is null) return;
        IsBusy = true;
        try
        {
            var fragment = await Task.Run(() => _library.LoadAsync(path));
            var positions = Project.Layout!.Positions;
            var left = SelectedNodeIds.Count == 0 ? 0 : SelectedNodeIds.Min(id => positions[id].X);
            var top = SelectedNodeIds.Count == 0 ? 0 : SelectedNodeIds.Min(id => positions[id].Y);
            var origin = new NodePosition(
                Math.Min(left + PasteStep, NodePosition.MaxCoordinate - fragment.Positions.Values.Max(point => point.X)),
                Math.Min(top + PasteStep, NodePosition.MaxCoordinate - fragment.Positions.Values.Max(point => point.Y)));
            var ids = _editor.Paste(fragment, origin);
            IsConnecting = false;
            UpdateSelection(ids);
            DocumentChanged();
            Inform($"Se insertó {Path.GetFileName(path)}. Conecta las entradas y salidas de la celda a la planta.");
        }
        finally { IsBusy = false; }
    }
}
