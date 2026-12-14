using System.Windows;
using System.Windows.Controls;
using Simulador.Desktop.ViewModels;

namespace Simulador.Desktop.Controls;

public partial class WorkspaceHeader : UserControl
{
    public WorkspaceHeader() => InitializeComponent();

    private void Preferences(object sender, System.Windows.RoutedEventArgs e) => Workspace?.EditPreferences();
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

    private MainViewModel Model => (MainViewModel)DataContext;
    private void BuildMode(object sender, RoutedEventArgs e) => Model.IsBuildMode = true;
    private void RunMode(object sender, RoutedEventArgs e) => Model.IsRunMode = true;
    private void AnalyzeMode(object sender, RoutedEventArgs e) => Model.IsAnalyzeMode = true;

    private void OpenDashboard(object sender, RoutedEventArgs e)
    {
        Model.IsRunMode = true;
        if (Model.IsRunMode) Model.DashboardExpanded = true;
    }

    private void OpenData(object sender, RoutedEventArgs e)
    {
        if (Workspace is not { } window || sender is not MenuItem { Tag: string index }) return;
        Model.IsBuildMode = true;
        if (!Model.IsBuildMode) return;
        window.ShowSettings = true;
        window.ProjectSettings.SettingsTabs.SelectedIndex = int.Parse(index, System.Globalization.CultureInfo.InvariantCulture);
    }

    private void About(object sender, RoutedEventArgs e) =>
        new BrandWindow { Owner = Workspace, WindowStartupLocation = WindowStartupLocation.CenterOwner }.ShowDialog();

    private void ShowShortcuts(object sender, RoutedEventArgs e) =>
        MessageBox.Show(Window.GetWindow(this), "Ctrl+N   Nuevo proyecto\nCtrl+O   Abrir proyecto\nCtrl+S   Guardar\nCtrl+Z   Deshacer\nCtrl+Y   Rehacer\n\nF5   Ejecutar o continuar\nF6   Pausar\nF10   Avanzar un evento\nCtrl+Mayús+F5   Reiniciar\nF11   Pantalla completa",
            "Atajos de teclado", MessageBoxButton.OK, MessageBoxImage.Information);
}
