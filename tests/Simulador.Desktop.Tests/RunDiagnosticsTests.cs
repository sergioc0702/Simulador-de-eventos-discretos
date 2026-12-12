using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class RunDiagnosticsTests
{
    [Fact]
    public async Task DashboardTracksTheSinkAcrossEditsAndRestart()
    {
        var view = new MainViewModel(new Dialogs(), TestServices.Projects());
        await view.RunForCaptureAsync();
        Assert.True(view.SelectNode("salida"));
        view.AddCard("Rate");
        view.AddCard("Count");
        view.AddCard("Count");
        Assert.Equal(2, view.Project.Dashboard.Cards.Count);
        Assert.Equal("360/h", view.CardValues[0].Value);
        view.UndoCommand.Execute(null);
        Assert.Equal("360/h", Assert.Single(view.CardValues).Value);
        view.RedoCommand.Execute(null);
        view.EditCard(view.CardValues[1].Card, -1);
        view.EditCard(view.CardValues[0].Card, title: "Producción");
        Assert.Equal("Producción", view.Project.Dashboard.Cards[0].Title);
        Assert.Equal("4", view.CardValues[0].Value);
        view.EditCard(view.CardValues[0].Card);
        view.RestartCommand.Execute(null);
        Assert.Equal("Sin datos", Assert.Single(view.CardValues).Value);
    }

    [Fact]
    public async Task Plant_pins_survive_restart_without_carrying_over_measurements()
    {
        var view = new MainViewModel(new Dialogs(), TestServices.Projects());
        view.ShowIndicators = true;
        await view.RunForCaptureAsync();
        Assert.True(view.SelectNode("salida"));
        view.TogglePinCommand.Execute(null);
        Assert.True(view.SelectNode("maquina"));
        Assert.Equal(2, view.IndicatorCards.Count);
        Assert.Equal(360, view.IndicatorCards.Single(c => c.Id == "salida").Data!.Rate);
        Assert.Equal(.4, view.IndicatorCards.Single(c => c.Id == "maquina").Data!.Window.Utilization, 8);
        view.RestartCommand.Execute(null);
        Assert.Equal(2, view.IndicatorCards.Count);
        Assert.All(view.IndicatorCards, card => Assert.Null(card.Data));
        view.ClearPinsCommand.Execute(null);
        Assert.Equal("maquina", Assert.Single(view.IndicatorCards).Id);
    }

    [Fact]
    public async Task ThePanelCanPauseOnTheMachineAndShowsUpcomingAndRecordedEvents()
    {
        var view = new MainViewModel(new Dialogs(), TestServices.Projects());
        view.DiagnosticsExpanded = true;
        view.Diagnostics.Element = view.Diagnostics.ElementOptions.Single(option => option.Id == "maquina");
        view.Diagnostics.AddBreakpointCommand.Execute(null);
        view.Diagnostics.LogEvents = true;

        await view.RunForCaptureAsync();
        Assert.True(view.ShowDiagnostics);
        Assert.True(view.IsPaused);
        Assert.Contains("Punto de parada", view.Status);
        Assert.Equal(4, view.PlantSnapshot!.Time);
        Assert.Equal(1, Assert.Single(view.Diagnostics.Connections!.Rows, r => r.To == "salida").Delivered);
        Assert.Equal(10, Assert.Single(view.Diagnostics.Upcoming).Time);
        Assert.Equal(new[] { "maquina", "entrada" }, view.Diagnostics.Journal.Select(entry => entry.Element));

        view.RestartCommand.Execute(null);
        Assert.Equal(0, Assert.Single(view.Diagnostics.Upcoming).Time);
        Assert.Empty(view.Diagnostics.Journal);
        Assert.All(view.Diagnostics.Connections!.Rows, r => Assert.Equal(0, r.Delivered));
        Assert.Single(view.Diagnostics.Breakpoints);

        view.AddNode(FlowNodeKind.Queue, new(8, 12));
        Assert.Empty(view.Diagnostics.Upcoming);
        Assert.Empty(view.Diagnostics.Breakpoints);
    }

    [Fact]
    public void InvalidConditionsStayOutOfTheActiveList()
    {
        var view = new MainViewModel(new Dialogs(), TestServices.Projects());
        view.DiagnosticsExpanded = true;
        view.Diagnostics.Condition = "contenido(no_existe) > 2";
        view.Diagnostics.AddBreakpointCommand.Execute(null);

        Assert.Empty(view.Diagnostics.Breakpoints);
        Assert.Contains("no_existe", view.Diagnostics.Error);
    }

    [Fact]
    public async Task OnlyOneLateralRunPanelIsOpenAtATime()
    {
        var view = new MainViewModel(new Dialogs(), TestServices.Projects());
        await view.StepForCaptureAsync();
        view.LiveChartsExpanded = true;
        Assert.True(view.ShowLiveCharts);
        view.DiagnosticsExpanded = true;
        Assert.True(view.ShowDiagnostics);
        Assert.False(view.ShowLiveCharts);
        view.LiveChartsExpanded = true;
        Assert.False(view.ShowDiagnostics);
        Assert.True(view.ShowLiveCharts);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
