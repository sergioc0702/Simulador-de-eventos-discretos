using System.Windows;
using System.Windows.Controls;
using Simulador.Desktop.ViewModels;

namespace Simulador.Desktop.Controls;

public partial class AnalysisPanel : UserControl
{
    public AnalysisPanel() => InitializeComponent();

    private void OpenSimulation(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel view) view.Mode = EditorMode.Run;
    }
}
