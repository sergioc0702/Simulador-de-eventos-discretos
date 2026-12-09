using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Simulador.Desktop.Controls;
using Simulador.Desktop.ViewModels;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed partial class WorkspaceLayoutTests
{
    [Fact]
    public async Task FitComparisonRemainsReadableAtMinimumWidth()
    {
        var fit = new DistributionFitViewModel(new DistributionEditorViewModel()) { Data = "1 2 3 4 5" };
        await fit.FitAsync();
        await OnDesktop(() =>
        {
            var dialog = new DistributionFitWindow(fit);
            dialog.Width = dialog.MinWidth;
            ShowTool(dialog);
            try
            {
                var grid = Control<DataGrid>(dialog, "Candidates");
                var scrolling = Descendants<ScrollViewer>(grid).First();
                Assert.Equal(ScrollBarVisibility.Auto, grid.HorizontalScrollBarVisibility);
                Assert.True(scrolling.ScrollableWidth > 0);
                scrolling.ScrollToRightEnd();
                Flush();
                Assert.True(scrolling.HorizontalOffset > 0);
                var verdict = Descendants<DataGridColumnHeader>(grid).Single(header => Equals(header.Content, "Veredicto"));
                Assert.InRange(verdict.TranslatePoint(new Point(verdict.ActualWidth, 0), grid).X, 1, grid.ActualWidth + 1);
            }
            finally { dialog.Close(); }
        });
    }

    [Fact]
    public async Task EditingMeasurementsClearsThePreviousFitAndOldErrors()
    {
        var fit = new DistributionFitViewModel(new DistributionEditorViewModel()) { Data = "2 2 2 2 2" };
        await fit.FitAsync();
        Assert.True(fit.CanUse);
        fit.Data = "invalid";
        Assert.False(fit.CanUse);
        Assert.False(fit.Use());
        Assert.Empty(fit.Summary);
        await fit.FitAsync();
        Assert.True(fit.HasError);
        fit.Data = "1 2 3 4 5";
        Assert.False(fit.HasError);
        await fit.FitAsync();
        Assert.True(fit.CanUse);
        fit.Data = "";
        Assert.Empty(fit.Rows);
        Assert.Null(fit.Histogram);
        Assert.False(fit.FitCommand.CanExecute(null));
    }

    [Fact]
    public async Task FitIgnoresResultsWhenMeasurementsChangeDuringCalculation()
    {
        var fit = new DistributionFitViewModel(new DistributionEditorViewModel()) { Data = "1 2 3 4 5" };
        fit.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName == nameof(fit.IsBusy) && fit.IsBusy) fit.Data = "6 6 6 6 6";
        };
        await fit.FitAsync();
        Assert.Empty(fit.Rows);
        Assert.False(fit.CanUse);
        await fit.FitAsync();
        Assert.Equal("Usar constante", fit.UseLabel);
    }

    [Fact]
    public Task ProcessCanvasGuidesTheFirstFlowAndKeepsSequenceActionsInBounds() => OnDesktop(() =>
    {
        var view = new MainViewModel(new Dialogs(), TestServices.Projects());
        var dialog = new ProcessCanvasWindow(view);
        ShowTool(dialog);
        try
        {
            Button Action(string label) => Descendants<Button>(dialog).Single(button => Equals(button.Content, label));
            void Click(string label)
            {
                var button = Action(label);
                Assert.True(button.IsEnabled);
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Flush();
            }

            var flows = Control<ListBox>(dialog, "Flows");
            var cards = Control<ListBox>(dialog, "Cards");
            Assert.Empty(flows.Items);
            Assert.False(Action("Quitar flujo").IsEnabled);
            Assert.Contains(Descendants<TextBlock>(dialog), block => block.IsVisible && block.Text.Contains("Nuevo flujo", StringComparison.Ordinal) && block.Text.Length > "Nuevo flujo".Length);
            Click("Nuevo flujo");
            Assert.Empty(cards.Items);
            Assert.False(Action("Quitar actividad").IsEnabled);
            Click("+ Esperar");
            Assert.False(Action("Subir").IsEnabled);
            Assert.False(Action("Bajar").IsEnabled);
            Assert.True(Action("Quitar actividad").IsEnabled);
            Click("+ Esperar");
            Assert.Equal(1, cards.SelectedIndex);
            Assert.True(Action("Subir").IsEnabled);
            Assert.False(Action("Bajar").IsEnabled);
            Click("Subir");
            Assert.Equal(0, cards.SelectedIndex);
            Assert.False(Action("Subir").IsEnabled);
            Assert.True(Action("Bajar").IsEnabled);
            Click("Quitar actividad");
            Assert.Equal(0, cards.SelectedIndex);
            Click("Quitar actividad");
            Assert.False(Action("Quitar actividad").IsEnabled);
            Click("Quitar flujo");
            Assert.False(Action("Quitar flujo").IsEnabled);
            Assert.Empty(view.Project.ProcessFlows);
        }
        finally { dialog.Close(); }
    });

    [Fact]
    public Task PlanPromptNamesTheActionAndClearsItsErrorWhenCorrected() => OnDesktop(() =>
    {
        var owner = new Window();
        ShowTool(owner);
        try
        {
            var dialog = new PlanInputWindow(owner, "Guardar vista", "Nombre de la vista", 60,
                _ => throw new ArgumentException("Ya existe una vista con ese nombre."));
            ShowTool(dialog);
            try
            {
                var save = Descendants<Button>(dialog).Single(button => button.IsDefault);
                var input = Control<TextBox>(dialog, "Input");
                var error = Control<TextBlock>(dialog, "ErrorText");
                Assert.Equal("Guardar vista", save.Content);
                Assert.False(save.IsEnabled);
                input.Text = "   ";
                Assert.False(save.IsEnabled);
                input.Text = "Planta";
                Assert.True(save.IsEnabled);
                save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.Contains("Ya existe", error.Text);
                input.Text = "Planta alta";
                Assert.Empty(error.Text);
                Assert.True(save.IsEnabled);
            }
            finally { dialog.Close(); }
        }
        finally { owner.Close(); }
    });

    private static void ShowTool(Window dialog)
    {
        dialog.Left = dialog.Top = -10000;
        dialog.ShowInTaskbar = dialog.ShowActivated = false;
        dialog.WindowStartupLocation = WindowStartupLocation.Manual;
        dialog.Show();
        Flush();
    }
}
