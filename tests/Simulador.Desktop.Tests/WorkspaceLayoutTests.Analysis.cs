using System.Windows;
using System.Windows.Controls;
using Simulador.Desktop.Controls;
using Simulador.Desktop.ViewModels;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed partial class WorkspaceLayoutTests
{
    [Fact]
    public Task EmptyAnalysisLeadsToSimulationAndEachMonitorCanBeClosedInPlace() => OnDesktop(() =>
    {
        var window = new MainWindow(TestServices.Projects(), new Dialogs())
        {
            Width = 1000, Height = 620, Left = -10000, Top = -10000, ShowActivated = false,
            ShowInTaskbar = false, CaptureMode = true
        };
        try
        {
            window.Show();
            var view = Assert.IsType<MainViewModel>(window.DataContext);
            view.Mode = EditorMode.Analyze;
            Flush();
            var results = Control<TabControl>(window.Analysis, "ResultTabs");
            var simulation = Control<Button>(window.Analysis, "GoToSimulation");
            Assert.True(simulation.IsVisible);
            results.SelectedItem = Control<TabItem>(window.Analysis, "ScenariosTab");
            Flush();
            Assert.False(simulation.IsVisible);
            Assert.True(Control<TextBlock>(window.Analysis, "EmptyScenarios").IsVisible);
            results.SelectedIndex = 0;
            Flush();
            simulation.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.True(view.IsRunMode);
            Assert.False(view.IsBusy);
            view.LiveChartsExpanded = true;
            Flush();
            var charts = Descendants<LiveChartsView>(window).Single(panel => panel.IsVisible);
            Control<Button>(charts, "ClosePanel").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.False(view.LiveChartsExpanded);
            view.DiagnosticsExpanded = true;
            Flush();
            var diagnostics = Descendants<RunDiagnosticsPanel>(window).Single(panel => panel.IsVisible);
            Control<Button>(diagnostics, "ClosePanel").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.False(view.DiagnosticsExpanded);
        }
        finally { window.Close(); }
    });
}
