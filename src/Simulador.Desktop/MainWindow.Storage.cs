using System.Windows;
using Simulador.Desktop.Controls;

namespace Simulador.Desktop;

public partial class MainWindow
{
    private void EditStorageOrders(object sender, RoutedEventArgs e)
    {
        var inspector = _viewModel.Inspector;
        if (!_viewModel.CanEditPlant || !inspector.IsStorage || !inspector.StorageByOrder) return;
        var dialog = new StorageOrdersWindow(inspector.StoragePickPlan, inspector.EffectiveUnit) { Owner = this };
        if (dialog.ShowDialog() != true) return;
        inspector.SetStoragePickPlan(dialog.Plan);
        _viewModel.Inform("Pulsa Aplicar para guardar los pedidos del almacén.");
    }
}
