using System.Windows;
using System.Windows.Controls;
using Simulador.Desktop.ViewModels;

namespace Simulador.Desktop.Controls;

public partial class WorkspaceRibbon : UserControl
{
    public WorkspaceRibbon() => InitializeComponent();

    private MainWindow? Workspace => Window.GetWindow(this) as MainWindow;

    private void ShowLibrary(object sender, RoutedEventArgs e) => Workspace?.SetExplorerTab(model: false);
    private void ShowModel(object sender, RoutedEventArgs e) => Workspace?.SetExplorerTab(model: true);
    private void ToggleProperties(object sender, RoutedEventArgs e) => Workspace?.ToggleProperties();
    private void ToggleBuildDiagnostics(object sender, RoutedEventArgs e) => Workspace?.ToggleBuildDiagnostics();
    private void ResetWorkspace(object sender, RoutedEventArgs e) => Workspace?.ResetWorkspace();

    private void ToggleFullScreen(object sender, RoutedEventArgs e)
    {
        if (Workspace is { } main) main.IsPlantFullScreen = !main.IsPlantFullScreen;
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
