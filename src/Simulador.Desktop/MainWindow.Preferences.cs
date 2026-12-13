using System.Windows;
using System.Windows.Media;
using Simulador.Desktop.Rendering;
using Simulador.Desktop.Services;

namespace Simulador.Desktop;

public partial class MainWindow
{
    private PersonalSettings _personal = new();

    private void RestorePreferences()
    {
        _personal = PersonalSettings.Load();
        ApplyAppearance(_personal);
        if (_personal.RememberLayout) LoadWorkspace();
        else ResetWorkspace();
        if (_viewModel.SpeedOptions.FirstOrDefault(item => item.Label == _personal.Speed) is { } speed)
            _viewModel.Speed = speed;
    }

    internal void EditPreferences()
    {
        var dialog = new PreferencesWindow(_personal, _viewModel.SpeedOptions) { Owner = this };
        if (dialog.ShowDialog() != true) return;
        var next = dialog.Selection;
        if (!next.Save())
        {
            MessageBox.Show(this, "No se guardaron los cambios. Comprueba los permisos de la carpeta local de Simulador.",
                "Preferencias", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        _personal = next;
        ApplyAppearance(next);
    }

    internal void ApplyAppearance(PersonalSettings settings)
    {
        var app = System.Windows.Application.Current;
        var dark = settings.IsDark;
        var resources = app.Resources;
        foreach (var (name, color) in DarkColors)
        {
            if (dark) resources[name] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
            else resources.Remove(name);
        }
        resources["WorkspaceFont"] = (double)settings.TextSize;
        FontSize = settings.TextSize;
        Surface.DarkCanvas = dark;
        Surface.ShowGrid = settings.Grid;
        Surface.InvalidateVisual();
        View3D.Background = new SolidColorBrush(settings.DarkSurround ? Color.FromRgb(32, 48, 60) : ScenePalette.Surround);
    }

    private static readonly (string, string)[] DarkColors =
    [
        ("Ink", "#EDF4F7"), ("MutedInk", "#B5CAD5"), ("ShellSurface", "#101C25"),
        ("PanelSurface", "#1A2B36"), ("Sheet", "#203541"), ("Divider", "#415967"),
        ("StrongDivider", "#627F8C"), ("Accent", "#58E1CD"), ("AccentTint", "#164C50"),
        ("ErrorInk", "#FFABAB"), ("ErrorTint", "#532B35"), ("Pressed", "#236068")
    ];
}
