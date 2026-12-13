using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using Simulador.Application;
using Simulador.Desktop.Controls;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;

namespace Simulador.Desktop;

public partial class MainWindow
{
    public static readonly DependencyProperty ShowObjectsProperty = DependencyProperty.Register(
        nameof(ShowObjects), typeof(bool), typeof(MainWindow), new PropertyMetadata(false, (owner, change) =>
        {
            if ((bool)change.NewValue) ((MainWindow)owner).ShowInventory = false;
        }));

    public static readonly DependencyProperty ShowInventoryProperty = DependencyProperty.Register(
        nameof(ShowInventory), typeof(bool), typeof(MainWindow), new PropertyMetadata(false, (owner, change) =>
        {
            if ((bool)change.NewValue) ((MainWindow)owner).ShowObjects = false;
        }));

    public static readonly DependencyProperty ShowInspectorProperty = DependencyProperty.Register(
        nameof(ShowInspector), typeof(bool), typeof(MainWindow), new PropertyMetadata(false, (owner, change) =>
        {
            if ((bool)change.NewValue) ((MainWindow)owner).ShowSettings = false;
        }));

    public static readonly DependencyProperty ShowSettingsProperty = DependencyProperty.Register(
        nameof(ShowSettings), typeof(bool), typeof(MainWindow), new PropertyMetadata(false, (owner, change) =>
        {
            if ((bool)change.NewValue) ((MainWindow)owner).ShowInspector = false;
        }));

    public static readonly DependencyProperty IsPlantFullScreenProperty = DependencyProperty.Register(
        nameof(IsPlantFullScreen), typeof(bool), typeof(MainWindow), new PropertyMetadata(false,
            (owner, change) => ((MainWindow)owner).ApplyFullScreen((bool)change.NewValue)));

    public static readonly DependencyProperty ExplorerPinnedProperty = DependencyProperty.Register(
        nameof(ExplorerPinned), typeof(bool), typeof(MainWindow), new PropertyMetadata(false));

    public static readonly DependencyProperty InspectorPinnedProperty = DependencyProperty.Register(
        nameof(InspectorPinned), typeof(bool), typeof(MainWindow), new PropertyMetadata(false));

    public static readonly DependencyProperty ShowPlantPropertiesProperty = DependencyProperty.Register(
        nameof(ShowPlantProperties), typeof(bool), typeof(MainWindow), new PropertyMetadata(false));

    private (bool Library, bool Model, bool Properties, bool Settings, bool Diagnostics) _windowedPanels;
    private (WindowStyle Style, ResizeMode Resize, WindowState State) _windowedChrome;

    public bool ShowObjects { get => (bool)GetValue(ShowObjectsProperty); set => SetValue(ShowObjectsProperty, value); }
    public bool ShowInventory { get => (bool)GetValue(ShowInventoryProperty); set => SetValue(ShowInventoryProperty, value); }
    public bool ShowInspector { get => (bool)GetValue(ShowInspectorProperty); set => SetValue(ShowInspectorProperty, value); }
    public bool ShowSettings { get => (bool)GetValue(ShowSettingsProperty); set => SetValue(ShowSettingsProperty, value); }
    public bool IsPlantFullScreen { get => (bool)GetValue(IsPlantFullScreenProperty); set => SetValue(IsPlantFullScreenProperty, value); }

    public bool ExplorerPinned { get => (bool)GetValue(ExplorerPinnedProperty); set => SetValue(ExplorerPinnedProperty, value); }
    public bool InspectorPinned { get => (bool)GetValue(InspectorPinnedProperty); set => SetValue(InspectorPinnedProperty, value); }
    public bool ShowPlantProperties { get => (bool)GetValue(ShowPlantPropertiesProperty); private set => SetValue(ShowPlantPropertiesProperty, value); }

    private void LoadWorkspace()
    {
        if (WorkspacePreferences.Load() is not { } layout)
        {
            ResetWorkspace();
            return;
        }

        ExplorerPinned = layout.ExplorerPinned;
        InspectorPinned = layout.InspectorPinned;
        ShowObjects = layout.Library && !layout.Model;
        ShowInventory = layout.Model;
        ShowInspector = layout.Properties;
    }

    private void SaveWorkspace()
    {
        var panels = IsPlantFullScreen ? _windowedPanels : (ShowObjects, ShowInventory, ShowInspector, ShowSettings, BuildDiagnostics.IsExpanded);
        new WorkspacePreferences(panels.Item1, panels.Item2, panels.Item3, ExplorerPinned, InspectorPinned).Save();
    }

    internal void ResetWorkspace()
    {
        foreach (var panel in _floating.Values.ToArray()) panel.Close();
        var dock = !IsPlantFullScreen && ActualWidth >= 1200;
        SetCurrentValue(ExplorerPinnedProperty, dock);
        SetCurrentValue(InspectorPinnedProperty, dock);
        SetCurrentValue(ShowInventoryProperty, false);
        SetCurrentValue(ShowSettingsProperty, false);
        SetCurrentValue(ShowObjectsProperty, dock);
        SetCurrentValue(ShowInspectorProperty, dock);
        BuildDiagnostics.IsExpanded = false;
    }

    internal void SetExplorerTab(bool model)
    {
        if (model) SetCurrentValue(ShowInventoryProperty, true);
        else if (_viewModel.IsBuildMode) SetCurrentValue(ShowObjectsProperty, true);
    }

    private void ShowLibraryTab(object sender, RoutedEventArgs e) => ActivateExplorerTab(sender, model: false);
    private void ShowModelTab(object sender, RoutedEventArgs e) => ActivateExplorerTab(sender, model: true);

    private void ActivateExplorerTab(object sender, bool model)
    {
        SetExplorerTab(model);
        if (sender is ToggleButton tab) tab.SetCurrentValue(ToggleButton.IsCheckedProperty, true);
    }

    internal void ToggleProperties() => SetCurrentValue(ShowInspectorProperty, !ShowInspector);
    internal void ToggleBuildDiagnostics() => BuildDiagnostics.IsExpanded = !BuildDiagnostics.IsExpanded;

    private void ApplyFullScreen(bool enabled)
    {
        if (enabled)
        {
            _windowedChrome = (WindowStyle, ResizeMode, WindowState);
            _windowedPanels = (ShowObjects, ShowInventory, ShowInspector, ShowSettings, BuildDiagnostics.IsExpanded);
            SetCurrentValue(ShowObjectsProperty, false);
            SetCurrentValue(ShowInventoryProperty, false);
            SetCurrentValue(ShowInspectorProperty, false);
            SetCurrentValue(ShowSettingsProperty, false);
            BuildDiagnostics.IsExpanded = false;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowState = WindowState.Maximized;
        }
        else
        {
            WindowState = WindowState.Normal;
            WindowStyle = _windowedChrome.Style;
            ResizeMode = _windowedChrome.Resize;
            WindowState = _windowedChrome.State;
            SetCurrentValue(ShowObjectsProperty, _windowedPanels.Library);
            SetCurrentValue(ShowInventoryProperty, _windowedPanels.Model);
            SetCurrentValue(ShowInspectorProperty, _windowedPanels.Properties);
            SetCurrentValue(ShowSettingsProperty, _windowedPanels.Settings);
            BuildDiagnostics.IsExpanded = _windowedPanels.Diagnostics;
        }
    }

    private bool HandleWorkspaceKey(KeyEventArgs e)
    {
        if (e.Key == Key.F11 && !_viewModel.IsAnalyzeMode && e.KeyboardDevice.Modifiers == ModifierKeys.None)
        {
            if (!e.IsRepeat) IsPlantFullScreen = !IsPlantFullScreen;
            return true;
        }
        if (e.Key != Key.Escape) return false;
        if (ElementLibrary.IsKeyboardFocusWithin && ElementLibrary.ClearSearch()) return true;
        if (InventorySearch.IsKeyboardFocused && InventorySearch.Text.Length > 0)
        {
            InventorySearch.Clear();
            return true;
        }
        if (_viewModel.IsConnecting)
        {
            _viewModel.IsConnecting = false;
            FocusPlant();
            return true;
        }
        if (View3D.CancelObjectMove())
        {
            _viewModel.Inform("Movimiento 3D cancelado.");
            return true;
        }
        if (Surface.CancelPlanPick())
        {
            _viewModel.Inform("Herramienta de plano cancelada.");
            return true;
        }
        if (ElementLibrary.IsVisible && !ExplorerPinned && !_floating.ContainsKey(PlantExplorer))
        {
            ShowObjects = false;
            FocusPlant();
            return true;
        }
        if (ProjectSettings.IsVisible || !IsPlantFullScreen) return false;
        IsPlantFullScreen = false;
        return true;
    }

    // Let the focused editor cancel its current cell or dropdown before closing the panel.
    private void WorkspaceKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || !ProjectSettings.IsVisible) return;
        ShowSettings = false;
        FocusPlant();
        e.Handled = true;
    }

    private void PlantRibbonVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsPlantFullScreen && _viewModel.IsAnalyzeMode) IsPlantFullScreen = false;
    }

    private void ObjectsVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true && !CaptureMode)
            Dispatcher.BeginInvoke(() => { if (ElementLibrary.IsVisible) ElementLibrary.FocusSearch(); }, DispatcherPriority.Input);
    }

    private void InventoryVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true && !CaptureMode)
            Dispatcher.BeginInvoke(() => { if (InventorySearch.IsVisible) InventorySearch.Focus(); }, DispatcherPriority.Input);
    }

    private void WorkspaceMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (ElementLibrary.IsVisible && !ExplorerPinned && !_floating.ContainsKey(PlantExplorer) && !PlantExplorer.IsMouseOver) ShowObjects = false;
    }

    private string? _inspectedNodeId;

    private void ResetInspectorScrollOnSelection(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.InspectorPage) or nameof(MainViewModel.AdvancedInspector)) InspectorScroll.ScrollToTop();
        if (e.PropertyName != nameof(MainViewModel.SelectedNodeId) || _inspectedNodeId == _viewModel.SelectedNodeId) return;
        _inspectedNodeId = _viewModel.SelectedNodeId;
        InspectorScroll.ScrollToTop();
    }

    private bool SelectPlantElement(string? id, bool toggle, bool preserveExisting)
    {
        if (!_viewModel.SelectNode(id, toggle, preserveExisting)) return false;
        if (id is not null && !toggle && _viewModel.IsBuildMode && !_viewModel.IsConnecting && !_viewModel.IsMove3D && !IsPlantFullScreen)
            SetCurrentValue(ShowInspectorProperty, true);
        return true;
    }

    private void AddPaletteObject(FlowNodeKind kind, MachinePreset preset)
    {
        if (!_viewModel.CanEditPlant) return;
        _viewModel.IsConnecting = false;
        if (!_viewModel.Is3D) AddPlantObject(kind, Surface.NextPlacement(), preset);
        else if (View3D.NextPlacement() is { } point) AddPlantObject(kind, point, preset);
        else _viewModel.Inform("Aleja la cámara o arrastra el objeto a un punto libre de la planta.");
    }

    private void AddPlantObject(FlowNodeKind kind, NodePosition position, MachinePreset preset)
    {
        var previous = _viewModel.Project;
        _viewModel.AddNode(kind, position, preset);
        if (ElementLibrary.IsVisible && !ExplorerPinned && !_floating.ContainsKey(PlantExplorer) && !ReferenceEquals(previous, _viewModel.Project) && !_viewModel.IsError)
        {
            ShowObjects = false;
            FocusPlant();
        }
    }

    private void InventorySearchChanged(object sender, TextChangedEventArgs e)
    {
        var query = PlantSearch.Terms(InventorySearch.Text);
        PlantInventory.Items.Filter = query.Length == 0 ? null : value => value is PlantItem item
            && query.All(term => PlantSearch.Matches(item.Id, term) || PlantSearch.Matches(item.Role, term));
    }

    private void InventorySearchKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || PlantInventory.Items.Count == 0 || PlantInventory.Items[0] is not PlantItem item) return;
        LocateInventoryItem(item);
        e.Handled = true;
    }

    private void InventorySelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PlantInventory.IsVisible && PlantInventory.SelectedItem is PlantItem item && item.Id != _viewModel.SelectedNodeId)
            LocateInventoryItem(item);
    }

    private void LocateInventoryItem(PlantItem item)
    {
        if (_viewModel.SelectNode(item.Id))
        {
            if (_viewModel.IsBuildMode && !IsPlantFullScreen) SetCurrentValue(ShowInspectorProperty, true);
            LocatePlantElement(item.Id, keepZoom: true);
        }
        else PlantInventory.GetBindingExpression(Selector.SelectedValueProperty)?.UpdateTarget();
    }

    private void CenterPlantElement(string id) => LocatePlantElement(id, keepZoom: false);

    private void LocatePlantElement(string id, bool keepZoom) => Dispatcher.BeginInvoke(() =>
    {
        if (_viewModel.Is3D) View3D.FocusElement(id, keepZoom);
        else Surface.FocusElement(id, keepZoom);
    }, DispatcherPriority.Loaded);

    private void FocusPlant()
    {
        if (_viewModel.Is3D) View3D.Focus();
        else Surface.Focus();
    }
}
