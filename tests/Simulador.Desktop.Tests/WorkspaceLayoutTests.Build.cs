using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Simulador.Desktop.Controls;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed partial class WorkspaceLayoutTests
{
    private static void CheckBuildPanels(MainWindow window, MainViewModel view)
    {
        var inspector = Control<Border>(window, "ElementInspector");
        var inspectorFields = Control<ScrollViewer>(window, "InspectorScroll");
        var settings = Control<UserControl>(window, "ProjectSettings");
        var apply = Control<Button>(window, "ApplyProperties");
        var sections = Descendants<Expander>(inspectorFields).Where(section => section.IsVisible).ToArray();
        foreach (var name in new[] { "Etapas adicionales", "Averías y turnos", "Operarios", "Disparadores" })
            Assert.False(Assert.Single(sections, section => Equals(section.Header, name)).IsExpanded);

        var capacity = Descendants<TextBox>(inspectorFields).Single(box =>
            box.GetBindingExpression(TextBox.TextProperty)?.ParentBinding.Path.Path == "Inspector.MachineCapacity");
        capacity.Text = "3";
        TogglePanel(window, "SettingsToggle", true);
        Assert.False(inspector.IsVisible);
        Assert.True(settings.IsVisible);
        var settingsTabs = Assert.IsType<TabControl>(settings.FindName("SettingsTabs"));
        Assert.Equal(new[] { "Corrida", "Parámetros", "Tablas", "Variantes", "Medidas" },
            settingsTabs.Items.Cast<TabItem>().Select(tab => tab.Header));
        settingsTabs.SelectedIndex = 3;
        TogglePanel(window, "InspectorToggle", true);
        Assert.False(settings.IsVisible);
        Assert.True(inspector.IsVisible);
        Assert.Equal("3", capacity.Text);
        Assert.True(view.Inspector.IsDirty);
        apply.Command.Execute(null);
        Assert.Equal(3, view.Project.Network.Nodes.OfType<ProcessorNodeDefinition>()
            .Single(node => node.Id == "maquina").Processor.Capacity);
        TogglePanel(window, "SettingsToggle", true);
        Assert.Equal(3, settingsTabs.SelectedIndex);
        RaiseKey(settingsTabs, Key.Escape);
        Assert.False(settings.IsVisible);
        Assert.Equal("maquina", view.SelectedNodeId);
    }

    private static void CheckBuildAndRun(MainWindow window, MainViewModel view)
    {
        var inspector = Control<Border>(window, "ElementInspector");
        var inspectorFields = Control<ScrollViewer>(window, "InspectorScroll");
        var library = Control<UserControl>(window, "ElementLibrary");
        var pin = Control<CheckBox>(library, "PinObjects");
        var search = Control<TextBox>(library, "ObjectsSearch");
        var connect = Control<Button>(Control<UserControl>(window, "PlantRibbon"), "ConnectButton");
        var plant = Control<GraphSurface>(window, "Surface");
        view.Mode = EditorMode.Build;
        view.SelectAllCommand.Execute(null);
        view.DeleteCommand.Execute(null);
        Assert.Empty(view.Project.Network.Nodes);
        TogglePanel(window, "InventoryToggle", false);
        TogglePanel(window, "ObjectsToggle", true);
        pin.IsChecked = true;
        var nodes = new List<string>();
        foreach (var kind in new[] { "entrada", "cola", "máquina", "salida" })
        {
            search.Text = kind;
            RaiseKey(search, Key.Enter);
            Flush();
            nodes.Add(Assert.IsType<string>(view.SelectedNodeId));
        }
        Assert.Equal(4, view.Project.Network.Nodes.Count);
        TogglePanel(window, "ObjectsToggle", false);
        connect.Command.Execute(null);
        Assert.True(view.IsConnecting);
        for (var i = 1; i < nodes.Count; i++) view.Connect(nodes[i - 1], nodes[i]);
        Assert.Equal(3, view.Project.Network.Nodes.Sum(node => node.Routing.Routes.Count));
        connect.Command.Execute(null);
        Assert.True(plant.SelectionRequest!(nodes[2], false, true));
        Flush();
        Assert.True(inspector.IsVisible);
        inspectorFields.ScrollToEnd();
        Flush();
        Assert.True(inspectorFields.VerticalOffset > 0);
        Assert.True(plant.SelectionRequest(nodes[0], false, false));
        Flush();
        Assert.Equal(0, inspectorFields.VerticalOffset);
        Assert.True(plant.SelectionRequest(nodes[2], false, false));
        Flush();
        var duration = Descendants<TextBox>(inspectorFields).Single(box =>
            ReferenceEquals(box.DataContext, view.Inspector.Service)
            && box.GetBindingExpression(TextBox.TextProperty)?.ParentBinding.Path.Path == "First");
        duration.Text = "6";
        var header = Control<FrameworkElement>(window, "ProjectHeader");
        var run = Descendants<Button>(header).Single(button => button.Command == view.RunCommand);
        Assert.True(run.IsVisible);
        run.Command.Execute(null);
        var timeout = Stopwatch.StartNew();
        while (view.IsBusy && timeout.Elapsed < TimeSpan.FromSeconds(10)) Flush();
        Assert.False(view.IsBusy, view.Status);
        Assert.True(view.IsRunMode, view.Status);
        Assert.True(view.PlantSnapshot?.CompletedCount > 0, view.Status);
        Assert.Equal(new ConstantDistribution(6), view.Project.Network.Nodes.OfType<ProcessorNodeDefinition>()
            .Single().Processor.ProcessingTime);
    }
}
