using System.Windows.Controls;
using System.Windows;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;

namespace Simulador.Desktop.Controls;

public partial class RunDiagnosticsPanel : UserControl
{
    public RunDiagnosticsPanel() => InitializeComponent();

    private void ExportJournalExcel(object sender, RoutedEventArgs e)
    {
        if (DataContext is RunDiagnosticsViewModel { HasJournal: true } diagnostics)
            ExcelDialogs.Save(Window.GetWindow(this), "bitácora", () => RunDiagnosticsViewModel.JournalSpreadsheet(diagnostics.Journal));
    }

    private void CloseMonitor(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this)?.DataContext is MainViewModel view) view.DiagnosticsExpanded = false;
    }
}
