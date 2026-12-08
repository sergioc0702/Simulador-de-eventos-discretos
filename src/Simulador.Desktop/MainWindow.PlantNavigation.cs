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
            Surface.HighlightConnection(null);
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
        Surface.HighlightConnection((link.From, link.To));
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
        BuildIssues.ItemsSource = _viewModel.ElementsWithoutDestination().ToArray();
    }

    private void LocateIssue(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: string id } && SelectPlantElement(id, false, false))
            LocatePlantElement(id, keepZoom: true);
    }
}
