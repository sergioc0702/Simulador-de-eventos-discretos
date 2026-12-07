using System.Windows;
using System.Windows.Controls;
using Simulador.Desktop.ViewModels;

namespace Simulador.Desktop.Controls;

public partial class WorkspaceRibbon : UserControl
{
    public WorkspaceRibbon() => InitializeComponent();

    private void OpenProcessCanvas(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel { CanEditPlant: true } model)
            new ProcessCanvasWindow(model) { Owner = Window.GetWindow(this) }.ShowDialog();
    }
}
