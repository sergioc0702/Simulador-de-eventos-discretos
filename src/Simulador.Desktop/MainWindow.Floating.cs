using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace Simulador.Desktop;

public partial class MainWindow
{
    private readonly Dictionary<Border, Window> _floating = new();

    private void ToggleFloatingPanel(object sender, RoutedEventArgs e)
    {
        if (sender == FloatExplorer) TogglePanel(PlantExplorer, FloatExplorer, "Biblioteca y modelo", ExplorerPin);
        else if (sender == FloatProperties) TogglePanel(ElementInspector, FloatProperties, "Propiedades", InspectorPin);
        else TogglePanel(SettingsHost, FloatSettings, "Configuración", null);
    }

    private void TogglePanel(Border host, Button button, string title, FrameworkElement? pin)
    {
        if (_floating.TryGetValue(host, out var current))
        {
            current.Close();
            return;
        }
        if (!host.IsVisible || host.Child is not FrameworkElement content) return;

        var width = host.Width;
        var panel = new Window
        {
            Owner = this, Tag = this, Title = title, DataContext = _viewModel,
            ShowInTaskbar = false, ShowActivated = !CaptureMode, WindowStyle = WindowStyle.ToolWindow,
            MinWidth = width + 20, Width = width + 54, MinHeight = 280,
            Height = Math.Clamp(host.ActualHeight + 40, 300, Math.Max(300, SystemParameters.WorkArea.Height - 60)),
            WindowStartupLocation = WindowStartupLocation.Manual
        };
        panel.SetResourceReference(BackgroundProperty, "Sheet");
        var position = host.PointToScreen(new Point());
        var logical = PresentationSource.FromVisual(this)!.CompositionTarget!.TransformFromDevice.Transform(position);
        panel.Left = logical.X - (host == PlantExplorer ? 0 : panel.Width - width);
        panel.Top = logical.Y - 30;
        panel.Resources.MergedDictionaries.Add(Resources);
        panel.SetBinding(IsEnabledProperty, new Binding(nameof(IsEnabled)) { Source = host, Mode = BindingMode.OneWay });
        panel.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.F11 && !args.IsRepeat)
            {
                IsPlantFullScreen = !IsPlantFullScreen;
                args.Handled = true;
            }
        };

        // Keep the host in the main tree so mode changes and F11 still drive visibility.
        _floating.Add(host, panel);
        host.Child = null;
        host.Width = 0;
        host.Margin = new Thickness(0);
        host.BorderThickness = new Thickness(0);
        if (pin != null) pin.Visibility = Visibility.Collapsed;
        button.Content = "↙";
        button.ToolTip = "Acoplar panel";
        panel.Content = content;
        host.IsVisibleChanged += SyncVisibility;
        panel.Closed += (_, _) =>
        {
            host.IsVisibleChanged -= SyncVisibility;
            _floating.Remove(host);
            panel.Content = null;
            button.ClearValue(ContentControl.ContentProperty);
            button.ClearValue(ToolTipProperty);
            if (pin != null) pin.Visibility = Visibility.Visible;
            host.ClearValue(MarginProperty);
            host.ClearValue(Border.BorderThicknessProperty);
            host.Width = width;
            host.Child = content;
        };
        panel.Show();

        void SyncVisibility(object sender, DependencyPropertyChangedEventArgs args)
        {
            if (host.IsVisible && IsVisible) panel.Show();
            else panel.Hide();
        }
    }
}
