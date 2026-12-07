using Simulador.Application;

namespace Simulador.Desktop.ViewModels;

internal sealed partial class MainViewModel
{
    internal bool PreparePlanEdit()
    {
        if (!CanEditPlant || !Is2D || !TryApplyInspector()) return false;
        IsConnecting = false;
        return true;
    }

    internal void SetPlan(PlantPlan plan, string message)
    {
        if (!CanEditPlant || !Is2D) return;
        _editor.SetPlan(plan);
        DocumentChanged();
        Inform(message);
    }
}
