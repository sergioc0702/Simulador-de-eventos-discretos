using System.Windows;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;

namespace Simulador.Desktop;

public partial class MainWindow
{
    private void ImportEmpiricalExcel(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: DistributionEditorViewModel editor })
            ExcelDialogs.Import(this, "Importar tabla de frecuencias", editor.ImportSpreadsheet);
    }

    private void ExportEmpiricalExcel(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: DistributionEditorViewModel editor })
            ExcelDialogs.Save(this, "frecuencias", editor.ExportSpreadsheet);
    }
}
