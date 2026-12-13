using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Simulador.Desktop;

public partial class MainWindow
{
    private void ResetProperties(object sender, RoutedEventArgs e) => _viewModel.ResetInspector();

    private void OpenAdvanced(object sender, RoutedEventArgs e) => OpenAdvancedInspector();

    internal void OpenAdvancedInspector()
    {
        if (!_viewModel.CanEditPlant || !_viewModel.Inspector.HasNode || InspectorEditor.Parent is not DockPanel parent) return;
        var dialog = new Window
        {
            Owner = Window.GetWindow(InspectorEditor) ?? this, DataContext = _viewModel, Title = $"Propiedades · {_viewModel.SelectionTitle}",
            Width = 680, Height = Math.Min(760, SystemParameters.WorkArea.Height * .9), MinWidth = 420, MinHeight = 360,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = System.Windows.Media.Brushes.White,
            ShowInTaskbar = false
        };
        dialog.Resources.MergedDictionaries.Add(Resources);
        dialog.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Escape && !Keyboard.IsKeyDown(Key.LeftAlt)) dialog.Close();
        };
        // Move the existing editor so the dialog and the sidebar share a single draft.
        var wasAdvanced = _viewModel.AdvancedInspector;
        _viewModel.AdvancedInspector = true;
        parent.Children.Remove(InspectorEditor);
        try
        {
            dialog.Content = InspectorEditor;
            dialog.ShowDialog();
        }
        finally
        {
            dialog.Content = null;
            parent.Children.Add(InspectorEditor);
            _viewModel.AdvancedInspector = wasAdvanced;
        }
    }

    private void InspectDoubleClick(string id)
    {
        if (!_viewModel.CanEditPlant || _viewModel.IsConnecting || !_viewModel.SelectNode(id)) return;
        ShowInspector = true;
        Dispatcher.BeginInvoke(OpenAdvancedInspector);
    }
}
