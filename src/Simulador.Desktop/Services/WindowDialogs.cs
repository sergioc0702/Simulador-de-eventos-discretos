using System.Windows;
using Microsoft.Win32;

namespace Simulador.Desktop.Services;

internal enum SaveChoice { Save, Discard, Cancel }
internal interface IWindowDialogs
{
    string? Open();
    string? Save(string? currentPath);
    SaveChoice Unsaved();
    string? OpenCell() => null;
    string? SaveCell() => null;
    /// <summary>Where to export the results: the tables go next to it as «name-elementos.csv» and so on.</summary>
    string? Export() => null;
    string? Report() => null;
}

internal sealed class WindowDialogs(Window owner) : IWindowDialogs
{
    private const string Filter = "Proyectos de SIMETRA (*.simetra;*.json)|*.simetra;*.json|Todos los archivos (*.*)|*.*";
    public string? Open()
    {
        var dialog = new OpenFileDialog { Filter = Filter, Title = "Abrir proyecto", CheckFileExists = true };
        return dialog.ShowDialog(owner) == true ? dialog.FileName : null;
    }
    internal static string SuggestedName(string? path)
    {
        if (path is null) return "planta.simetra";
        var name = System.IO.Path.GetFileName(path);
        var stem = name.EndsWith(".sim.json", StringComparison.OrdinalIgnoreCase)
            ? name[..^9] : System.IO.Path.GetFileNameWithoutExtension(name);
        return stem + ".simetra";
    }

    public string? Save(string? currentPath)
    {
        var dialog = new SaveFileDialog { Filter = "Proyecto SIMETRA (*.simetra)|*.simetra", Title = "Guardar proyecto",
            DefaultExt = ".simetra", FileName = SuggestedName(currentPath),
            InitialDirectory = currentPath is null ? "" : System.IO.Path.GetDirectoryName(currentPath) ?? "", AddExtension = true };
        return dialog.ShowDialog(owner) == true ? dialog.FileName : null;
    }
    private const string CellFilter = "Celdas de biblioteca (*.simcelda)|*.simcelda";
    public string? OpenCell()
    {
        var dialog = new OpenFileDialog { Title = "Insertar celda de biblioteca", Filter = CellFilter, CheckFileExists = true };
        return dialog.ShowDialog(owner) == true ? dialog.FileName : null;
    }
    public string? SaveCell()
    {
        var dialog = new SaveFileDialog { Title = "Guardar selección como celda", Filter = CellFilter,
            FileName = "Celda", DefaultExt = ".simcelda", AddExtension = true };
        return dialog.ShowDialog(owner) == true ? dialog.FileName : null;
    }

    public string? Export()
    {
        var dialog = new SaveFileDialog
        {
            Filter = "Tablas CSV (*.csv)|*.csv", Title = "Exportar resultados: un archivo .csv por tabla", DefaultExt = ".csv",
            FileName = "resultados.csv", AddExtension = true, OverwritePrompt = false
        };
        return dialog.ShowDialog(owner) == true ? dialog.FileName : null;
    }
    public string? Report()
    {
        var dialog = new SaveFileDialog
        {
            Filter = "Informe HTML (*.html)|*.html", Title = "Guardar informe de simulación",
            DefaultExt = ".html", FileName = "informe.html", AddExtension = true
        };
        return dialog.ShowDialog(owner) == true ? dialog.FileName : null;
    }

    public SaveChoice Unsaved() => MessageBox.Show(owner, "Hay cambios sin guardar. ¿Quieres guardarlos antes de continuar?", "Cambios del proyecto",
        MessageBoxButton.YesNoCancel, MessageBoxImage.Question) switch
    {
        MessageBoxResult.Yes => SaveChoice.Save, MessageBoxResult.No => SaveChoice.Discard, _ => SaveChoice.Cancel
    };
}
