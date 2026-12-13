using System.Windows;
using Simulador.Application.Editing;
using Simulador.Desktop.Controls;

namespace Simulador.Desktop;

public partial class MainWindow
{
    private void EditConveyorPoints(object sender, RoutedEventArgs e)
    {
        if (!_viewModel.CanEditPlant || !_viewModel.Inspector.IsConveyor) return;
        try
        {
            var inspector = _viewModel.Inspector;
            var length = EditorNumber.Real(inspector.BeltLength, "Largo de la cinta");
            if (length <= 0) throw new ArgumentException("Escribe un largo de cinta mayor que cero.");
            var window = new ConveyorPointsWindow(length, inspector.BeltCheckpoints, inspector.EffectiveUnit) { Owner = this };
            if (window.ShowDialog() == true)
            {
                inspector.SetBeltCheckpoints(window.Checkpoints);
                _viewModel.Inform("Pulsa Aplicar para guardar los puntos de la cinta.");
            }
        }
        catch (ArgumentException error) { _viewModel.ShowError(error); }
    }
}
