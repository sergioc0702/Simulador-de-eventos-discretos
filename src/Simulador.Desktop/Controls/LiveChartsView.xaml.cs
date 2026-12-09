using System.Windows;
using Simulador.Desktop.ViewModels;
using System.Windows.Controls;

namespace Simulador.Desktop.Controls;

public partial class LiveChartsView : UserControl
{
    public LiveChartsView() => InitializeComponent();

    private void CloseMonitor(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this)?.DataContext is MainViewModel view) view.LiveChartsExpanded = false;
    }
}
