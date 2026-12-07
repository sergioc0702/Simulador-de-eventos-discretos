using Simulador.Application.Execution;
using Simulador.Engine;

namespace Simulador.Desktop.ViewModels;

internal sealed partial class MainViewModel
{
    public bool CanInspectStorage => IsRunMode && Inspector.IsStorage &&
        _session is { State: RunSessionState.Paused or RunSessionState.Finished };

    internal StorageInventory? ReadSelectedStorage() =>
        CanInspectStorage && _selectedId is { } id ? _session!.ReadStorage(id) : null;
}
