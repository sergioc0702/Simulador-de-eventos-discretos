using System.Windows;
using Microsoft.Win32;

namespace Simulador.Desktop.Services;

internal enum SaveChoice { Save, Discard, Cancel }
internal interface IWindowDialogs
{
    string? Open();
    string? Save(string? currentPath);
    SaveChoice Unsaved();
}

internal sealed class WindowDialogs(Window owner) : IWindowDialogs
{
    private const string Filter = "Proyectos de Simulador (*.sim.json;*.json)|*.sim.json;*.json|Todos los archivos (*.*)|*.*";
    public string? Open()
    {
        var dialog = new OpenFileDialog { Filter = Filter, Title = "Abrir proyecto", CheckFileExists = true };
        return dialog.ShowDialog(owner) == true ? dialog.FileName : null;
    }
    public string? Save(string? currentPath)
    {
        var dialog = new SaveFileDialog { Filter = Filter, Title = "Guardar proyecto", DefaultExt = ".sim.json", FileName = currentPath ?? "planta.sim.json", AddExtension = true };
        return dialog.ShowDialog(owner) == true ? dialog.FileName : null;
    }
    public SaveChoice Unsaved() => MessageBox.Show(owner, "Hay cambios sin guardar. ¿Quieres guardarlos antes de continuar?", "Cambios del proyecto",
        MessageBoxButton.YesNoCancel, MessageBoxImage.Question) switch
    {
        MessageBoxResult.Yes => SaveChoice.Save, MessageBoxResult.No => SaveChoice.Discard, _ => SaveChoice.Cancel
    };
}
