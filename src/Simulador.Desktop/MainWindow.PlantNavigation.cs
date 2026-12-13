using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using Simulador.Application;
using Simulador.Desktop.Controls;
using Simulador.Desktop.ViewModels;
using Simulador.Model;

namespace Simulador.Desktop;

public partial class MainWindow
{
    private SimulationProject? _diagnosedProject;

    internal void PrepareWorkspaceCapture()
    {
        ExplorerPinned = InspectorPinned = ShowInspector = true;
        SetExplorerTab(model: true);
        _viewModel.SelectNode("maquina");
        _viewModel.Inspector.SelectedRoute = _viewModel.Inspector.Routes.Single();
        _viewModel.RemoveRouteCommand.Execute(null);
        _viewModel.ApplyCommand.Execute(null);
        ToggleBuildDiagnostics();
        _viewModel.ConnectCommand.Execute(null);
        Surface.ChooseConnectionEndpoint("maquina");
        UpdateLayout();
        Surface.FitToContent();
        Surface.PreviewConnectionTo("salida");
    }

    private void RefreshPlantNavigation(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.CanEditPlant)) ApplyPlantEditability();

        if (e.PropertyName is nameof(MainViewModel.SelectedNodeId) or nameof(MainViewModel.Project))
        {
            HighlightRoute(null);
            UpdateConnectionPanel();
        }

        if (e.PropertyName == nameof(MainViewModel.Project) && BuildDiagnostics.IsExpanded) UpdateBuildDiagnostics();
    }

    private void ApplyPlantEditability() => Surface.AllowEditing = View3D.AllowEditing = _viewModel.CanEditPlant;

    private void RefreshConnectionPanel(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true) UpdateConnectionPanel();
    }

    private void UpdateConnectionPanel()
    {
        // Hidden inspection does not scan the plant on each edit.
        if (_viewModel is null || !ElementInspector.IsVisible) return;
        ShowPlantProperties = _viewModel.SelectedNodeIds.Count == 0;
        var nodes = _viewModel.Project.Network.Nodes;
        var selected = _viewModel.SelectedNodeIds.Count == 1
            ? nodes.FirstOrDefault(node => node.Id == _viewModel.SelectedNodeId) : null;
        if (selected is null or WaypointNodeDefinition or ResourceNodeDefinition or OperatorPoolNodeDefinition or TransporterPoolNodeDefinition)
        {
            ConnectionsPanel.Visibility = Visibility.Collapsed;
            ConnectionsPanel.SetConnections([], []);
            return;
        }

        ConnectionsPanel.Visibility = Visibility.Visible;
        ConnectionsPanel.SetConnections(
            nodes.Where(node => node is not WaypointNodeDefinition && node.Routing.Routes.Any(route => route.TargetId == selected.Id))
                .Select(node => new PlantConnectionsPanel.Endpoint(node.Id, node.Id, selected.Id)),
            selected.Routing.Routes.Select(route => new PlantConnectionsPanel.Endpoint(route.TargetId, selected.Id, route.TargetId)));
    }

    private void InspectLink(PlantConnectionsPanel.Endpoint link)
    {
        LocatePlantElement(link.Label, keepZoom: true);
        HighlightRoute((link.From, link.To));
    }

    internal void HighlightRoute((string From, string To)? route)
    {
        Surface.HighlightConnection(route);
        View3D.HighlightConnection(route);
    }

    private void OutputSelected(object sender, SelectionChangedEventArgs e)
    {
        if (sender is DataGrid { SelectedItem: RouteViewModel item } && _viewModel?.SelectedNodeId is { } from)
            HighlightRoute((from, item.TargetId));
    }

    private void EditRoute(string from, string to)
    {
        if (_viewModel.IsBuildMode && SelectPlantElement(from, false, false))
        {
            _viewModel.AdvancedInspector = true;
            _viewModel.InspectorPage = "Flujo";
            RoutingDetails.IsExpanded = true;
            _viewModel.Inspector.SelectedRoute = _viewModel.Inspector.Routes.FirstOrDefault(r => r.TargetId == to);
            OutputGrid.BringIntoView();
        }
        HighlightRoute((from, to));
    }

    private void OpenViewTools(object sender, RoutedEventArgs e)
    {
        if (sender is Button button) OpenPlanMenu(button);
    }

    private void BuildDiagnosticsChanged(object sender, RoutedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, BuildDiagnostics)) UpdateBuildDiagnostics();
    }

    private void UpdateBuildDiagnostics()
    {
        if (_viewModel is null || ReferenceEquals(_diagnosedProject, _viewModel.Project)) return;
        _diagnosedProject = _viewModel.Project;
        BuildIssues.ItemsSource = _viewModel.ConnectionIssues().ToArray();
    }

    private void LocateIssue(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: MainViewModel.PortIssue { Id: var id } } && SelectPlantElement(id, false, false))
            LocatePlantElement(id, keepZoom: true);
    }
}
