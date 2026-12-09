using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Simulador.Desktop.Controls;
using Simulador.Desktop.ViewModels;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed partial class WorkspaceLayoutTests
{
    [Fact]
    public Task ProjectSectionsKeepTableDraftsAndFollowProgrammaticNavigation() => WithProjectSettings((settings, _) =>
    {
        var sections = Descendants<ComboBox>(settings).Single(box => AutomationProperties.GetName(box) == "Sección del proyecto");
        var tabs = Control<TabControl>(settings, "SettingsTabs");
        Assert.Equal(5, sections.Items.Count);
        Assert.Equal(0, sections.SelectedIndex);
        sections.SetCurrentValue(Selector.SelectedIndexProperty, 2);
        Flush();
        var tables = Assert.Single(Descendants<GlobalTablesPanel>(settings));
        var name = Control<TextBox>(tables, "TableName");
        name.Text = "tiempos";
        Control<TextBox>(tables, "Cells").Text = "2; 5";
        Control<TabItem>(settings, "MeasuresTab").IsSelected = true;
        Flush();
        Assert.Equal(4, sections.SelectedIndex);
        sections.SetCurrentValue(Selector.SelectedIndexProperty, 2);
        Flush();
        Assert.Equal(2, tabs.SelectedIndex);
        Assert.Equal("tiempos", name.Text);
        Assert.Equal("2; 5", Control<TextBox>(tables, "Cells").Text);
    });

    [Fact]
    public Task ProjectRunSettingsCanBeAppliedAtEitherEndOfTheForm() => WithProjectSettings((settings, view) =>
    {
        var apply = Descendants<Button>(settings).Single(button => button.Command == view.ApplyProjectCommand);
        var name = Descendants<TextBox>(settings).Single(box => AutomationProperties.GetName(box) == "Nombre del proyecto");
        var scroller = Descendants<ScrollViewer>(settings).Single(scroll => Descendants<TextBox>(scroll).Contains(name));
        Assert.True(scroller.ScrollableHeight > 0);
        var first = apply.TranslatePoint(new Point(), settings);
        Assert.InRange(first.Y, 0, settings.ActualHeight - apply.ActualHeight);
        name.SetCurrentValue(TextBox.TextProperty, "Proyecto de prueba");
        scroller.ScrollToEnd();
        Flush();
        Assert.True(scroller.VerticalOffset > 0);
        Assert.Equal(first, apply.TranslatePoint(new Point(), settings));
        Assert.True(apply.IsEnabled);
        apply.Command.Execute(null);
        Assert.Equal("Proyecto de prueba", view.Project.Name);
    });

    [Fact]
    public Task CompactMeasuresCanBeEditedAndSavedAtInspectorWidth() => WithProjectSettings((settings, view) =>
    {
        Control<TabItem>(settings, "MeasuresTab").IsSelected = true;
        view.Observations.AddMeasureCommand.Execute(null);
        Flush();
        var expression = Descendants<TextBox>(settings).Single(box => AutomationProperties.GetName(box) == "Expresión de la medida");
        Assert.True(expression.ActualWidth >= 180, $"La expresión dispone de {expression.ActualWidth} DIP.");
        expression.SetCurrentValue(TextBox.TextProperty, "salidas_hora * 2");
        var goal = Descendants<ComboBox>(settings).Single(box => AutomationProperties.GetName(box) == "Objetivo de la medida");
        Assert.Contains("Minimizar", goal.Items.Cast<string>());
        goal.SetCurrentValue(Selector.SelectedItemProperty, "Minimizar");
        view.Observations.SaveMeasuresCommand.Execute(null);
        Assert.Equal("salidas_hora * 2", Assert.Single(view.Project.Measures).Expression);
        Assert.Equal("Minimizar", Assert.Single(view.Observations.Measures).Goal);
    });

    [Fact]
    public Task CompactParameterRowsOfferSpaceForTheBaseValue() => WithProjectSettings((settings, view) =>
    {
        view.ModelParameters.Name = "Ciclo";
        view.ModelParameters.ExposeCommand.Execute(null);
        Control<TabControl>(settings, "SettingsTabs").SelectedIndex = 1;
        Flush();
        var field = Descendants<TextBox>(settings).Single(box => AutomationProperties.GetName(box) == "Ciclo");
        Assert.True(field.ActualWidth >= 90, $"El valor base dispone de {field.ActualWidth} DIP.");
        field.SetCurrentValue(TextBox.TextProperty, "8");
        var apply = Descendants<Button>(settings).Single(button => button.Command == view.ModelParameters.Selected!.ApplyCommand);
        apply.Command.Execute(null);
        Assert.Equal(8, view.Project.GetParameterValue("Ciclo"));
    });

    [Fact]
    public Task VariantSweepOpensWithoutLosingTheVariantDraft() => WithProjectSettings((settings, view) =>
    {
        Control<TabItem>(settings, "VariantsTab").IsSelected = true;
        view.ModelVariants.Name = "Prueba";
        Flush();
        var sweep = Descendants<Expander>(settings).Single(section => Equals(section.Header, "Barrido y optimización"));
        Assert.False(sweep.IsExpanded);
        sweep.IsExpanded = true;
        Flush();
        Assert.Contains(Descendants<Button>(sweep), button => button.Command == view.ModelVariants.OptimizeCommand && button.IsVisible);
        Assert.Equal("Prueba", view.ModelVariants.Name);
        Assert.Empty(view.Project.Variants);
    });

    [Fact]
    public Task GlobalTablesEnableRemovalOnlyAfterSavingAndReportTheResult() => WithProjectSettings((settings, view) =>
    {
        Control<TabControl>(settings, "SettingsTabs").SelectedIndex = 2;
        Flush();
        var tables = Assert.Single(Descendants<GlobalTablesPanel>(settings));
        var remove = Descendants<Button>(tables).Single(button => Equals(button.Content, "Eliminar"));
        Assert.False(remove.IsEnabled);
        Control<TextBox>(tables, "TableName").Text = "tiempos";
        Control<TextBox>(tables, "Cells").Text = "2; 5";
        var save = Descendants<Button>(tables).Single(button => Equals(button.Content, "Guardar tabla"));
        save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Flush();
        Assert.Equal("tiempos", Assert.Single(view.Project.Network.Tables).Name);
        Assert.True(remove.IsEnabled);
        Assert.Contains("guardada", Control<TextBlock>(tables, "Message").Text);
        remove.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Flush();
        Assert.Empty(view.Project.Network.Tables);
        Assert.False(remove.IsEnabled);
    });

    private Task WithProjectSettings(Action<ProjectSettingsPanel, MainViewModel> check) => OnDesktop(() =>
    {
        var view = new MainViewModel(new Dialogs(), TestServices.Projects());
        var settings = new ProjectSettingsPanel { DataContext = view, Width = 324 };
        var window = new Window
        {
            Content = settings, Width = 360, Height = 410, Left = -10000, Top = -10000,
            ShowInTaskbar = false, ShowActivated = false
        };
        try
        {
            window.Show();
            Flush();
            check(settings, view);
        }
        finally { window.Close(); }
    });
}
