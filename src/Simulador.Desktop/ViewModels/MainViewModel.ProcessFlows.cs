using Simulador.Model;

namespace Simulador.Desktop.ViewModels;

internal sealed partial class MainViewModel
{
    internal void ApplyProcessFlows(IReadOnlyList<ProcessFlowDefinition> flows)
    {
        _editor.SetProcessFlows(flows);
        DocumentChanged();
        Inform("Lienzo de fichas aplicado.");
    }
}
