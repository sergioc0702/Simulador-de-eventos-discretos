using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using Simulador.Desktop.Controls;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;

namespace Simulador.Desktop;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private Point _paletteStart;
    private bool _closing, _allowClose;
    internal bool CaptureMode { get; set; }
    internal async Task PrepareCaptureAsync()
    {
        await _viewModel.RunForCaptureAsync();
        _viewModel.SelectNode("maquina");
    }
    internal async Task PrepareGroupCaptureAsync()
    {
        _viewModel.SelectAllCommand.Execute(null);
        _viewModel.CopyCommand.Execute(null);
        _viewModel.PasteCommand.Execute(null);
        _viewModel.MoveNodes(_viewModel.SelectedNodeIds.ToDictionary(id => id, id =>
            new Simulador.Application.NodePosition(_viewModel.Project.Layout!.Positions[id].X, _viewModel.Project.Layout.Positions[id].Y + 150)));
        await _viewModel.RunForCaptureAsync();
        Surface.FitToContent();
    }
    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainViewModel(new WindowDialogs(this));
        DataContext = _viewModel;
        Surface.SelectionRequest = _viewModel.SelectNode;
        Surface.AddRequested += _viewModel.AddNode;
        Surface.SelectionSetRequest = _viewModel.SetSelectedNodes;
        Surface.MoveRequested += _viewModel.MoveNodes;
        Surface.ConnectionRequested += _viewModel.Connect;
        Surface.InstructionChanged += message => _viewModel.Inform(message);
        Surface.ZoomChanged += zoom => ZoomText.Text = zoom.ToString("P0");
        _viewModel.FitRequested += () => Dispatcher.BeginInvoke(Surface.FitToContent, DispatcherPriority.Loaded);
        Loaded += (_, _) => Surface.FitToContent();
    }
    private void AddElement(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: FlowNodeKind kind }) _viewModel.AddNode(kind, Surface.NextPlacement());
    }
    private void PaletteMouseDown(object sender, MouseButtonEventArgs e) => _paletteStart = e.GetPosition(this);
    private void PaletteMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || sender is not Button { Tag: FlowNodeKind kind } button) return;
        var position = e.GetPosition(this);
        if (Math.Abs(position.X - _paletteStart.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(position.Y - _paletteStart.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        DragDrop.DoDragDrop(button, new DataObject(GraphSurface.NodeDragFormat, kind), DragDropEffects.Copy);
        e.Handled = true;
    }
    private void WindowKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control) && e.Key is Key.Z or Key.Y or Key.C or Key.V or Key.A && Keyboard.FocusedElement is TextBoxBase textBox)
        {
            // Editing text must not undo an unrelated graph operation, even with an empty text history.
            var command = e.Key switch
            {
                Key.C => ApplicationCommands.Copy,
                Key.V => ApplicationCommands.Paste,
                Key.A => ApplicationCommands.SelectAll,
                Key.Y => ApplicationCommands.Redo,
                _ => Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? ApplicationCommands.Redo : ApplicationCommands.Undo
            };
            if (command.CanExecute(null, textBox)) command.Execute(null, textBox);
            e.Handled = true;
            return;
        }
        if (e.Key == Key.Escape) _viewModel.IsConnecting = false;
        if (e.Key == Key.Delete && Keyboard.FocusedElement is not (TextBox or ComboBox or DataGridCell) && _viewModel.DeleteCommand.CanExecute(null))
        {
            _viewModel.DeleteCommand.Execute(null);
            e.Handled = true;
        }
    }
    private async void WindowClosing(object? sender, CancelEventArgs e)
    {
        if (_allowClose || CaptureMode) return;
        e.Cancel = true;
        if (_closing) return;
        _closing = true;
        try
        {
            if (await _viewModel.ConfirmAbandonAsync()) { _allowClose = true; Close(); }
        }
        finally { _closing = false; }
    }
}
