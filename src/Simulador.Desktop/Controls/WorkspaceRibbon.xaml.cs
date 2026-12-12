using System.Windows;
using System.Windows.Controls;
using Simulador.Desktop.ViewModels;

namespace Simulador.Desktop.Controls;

public partial class WorkspaceRibbon : UserControl
{
    public WorkspaceRibbon() => InitializeComponent();

    private void FitTools(object sender, SizeChangedEventArgs e)
    {
        FileTools.Visibility = e.NewSize.Width >= 1210 ? Visibility.Visible : Visibility.Collapsed;
        EditTools.Visibility = e.NewSize.Width >= 1080 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ArrangeMenu(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        var menu = button.ContextMenu!;
        menu.DataContext = DataContext;
        menu.PlacementTarget = button;
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        menu.IsOpen = true;
    }

    private void OpenPlanTools(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && Window.GetWindow(this) is MainWindow main) main.OpenPlanMenu(button);
    }

    private void OpenStorageInventory(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel model && model.ReadSelectedStorage() is { } inventory)
            new StorageInventoryWindow(inventory) { Owner = Window.GetWindow(this) }.ShowDialog();
    }

    private void OpenProcessCanvas(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel { CanEditPlant: true } model)
            new ProcessCanvasWindow(model) { Owner = Window.GetWindow(this) }.ShowDialog();
    }
}
