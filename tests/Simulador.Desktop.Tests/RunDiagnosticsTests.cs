using Simulador.Application;
using Simulador.Application.Execution;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class RunDiagnosticsTests
{
    [Fact]
    public async Task LessonTracksManualConnectionsAndExplainsMissingRoutes()
    {
        var view = new MainViewModel(new Dialogs(), TestServices.Projects());
        await view.BeginLessonAsync();
        await view.RunForCaptureAsync();
        Assert.Contains("entrada", view.Status);
        for (int i = 0; i < 4; i++) await view.AdvanceLessonAsync();
        await view.RunForCaptureAsync();
        Assert.Contains("Conectar", view.Status);
        var nodes = view.Project.Network.Nodes;
        view.Connect(nodes[0].Id, nodes[2].Id);
        Assert.Equal("Seguir sin guía", view.LessonAction);
        view.UndoCommand.Execute(null);
        Assert.Equal("Paso 5 de 8", view.LessonTitle);
        view.Connect(nodes[0].Id, nodes[1].Id);
        Assert.Equal("Paso 6 de 8", view.LessonTitle);
        view.DismissLesson.Execute(null);
        Assert.False(view.LessonVisible);
        Assert.Single(view.Project.Network.Nodes[0].Routing.Routes);
    }

    [Fact]
    public async Task FirstLineUsesRealHistoryAndReportsActualOutputs()
    {
        var view = new MainViewModel(new Dialogs(), TestServices.Projects());
        await view.BeginLessonAsync();
        Assert.True(view.LessonVisible);
        Assert.Empty(view.Project.Network.Nodes);
        await view.AdvanceLessonAsync();
        view.UndoCommand.Execute(null);
        Assert.Empty(view.Project.Network.Nodes);
        view.RedoCommand.Execute(null);
        for (int i = 0; i < 3; i++) await view.AdvanceLessonAsync();
        Assert.Equal(4, view.Project.Network.Nodes.Count);
        for (int i = 0; i < 3; i++) await view.AdvanceLessonAsync();
        Assert.Empty(view.ConnectionIssues());
        view.Speed = view.SpeedOptions.Single(s => s.Label == "Máxima");
        await view.AdvanceLessonAsync();
        Assert.Equal(4, view.PlantSnapshot!.CompletedCount);
        Assert.Contains("4", view.LessonText);
        await view.BeginLessonAsync();
        Assert.Equal(4, view.Project.Network.Nodes.Count); // unsaved changes, dialog cancelled
        view.AdoptForCapture(view.Project);
        Assert.False(view.LessonVisible);
    }

    [Fact]
    public async Task ProjectMinutesKeepHourlyRatesAndElapsedClock()
    {
        var view = new MainViewModel(new Dialogs(), TestServices.Projects())
        {
            ProjectUnit = DurationUnit.Minutes, ClockAsDuration = true
        };
        await view.RunForCaptureAsync();
        Assert.Contains("00:00:40", view.WorkspaceClockText);
        Assert.EndsWith(" min", view.Results.ResidenceText);
        view.SelectNode("salida");
        view.LiveInspector = true;
        Assert.EndsWith(" min", view.ObjectMetrics.Single(row => row.Card.Metric == "Time").Value);
        Assert.Equal("360/h", view.ObjectMetrics.Single(row => row.Card.Metric == "Rate").Value);
    }

    [Fact]
    public async Task ContextInspectorFollowsSelectionAndClearsMeasurementsOnRestart()
    {
        var view = new MainViewModel(new Dialogs(), TestServices.Projects());
        await view.RunForCaptureAsync();
        view.LiveInspector = true;
        view.SelectNode("maquina");
        Assert.True(view.ShowLiveInspector);
        Assert.Equal(new[] { "Count", "Content", "Use" }, view.MainMetrics.Select(row => row.Card.Metric));
        Assert.True(view.HasExtraMetrics);
        Assert.Equal(view.ObjectMetrics.Count, view.MainMetrics.Concat(view.ExtraMetrics).Distinct().Count());
        Assert.Equal(.4, view.ObjectStates.Single(s => s.Key.State == MachineLight.Working).Fraction, 8);
        view.SelectNode("salida");
        Assert.Empty(view.ObjectStates);
        Assert.Equal("360/h", view.ObjectMetrics.Single(r => r.Card.Metric == "Rate").Value);
        view.RestartCommand.Execute(null);
        Assert.All(view.ObjectMetrics, row => Assert.Equal("Sin datos", row.Value));
        view.DashboardExpanded = true;
        Assert.False(view.ShowLiveInspector);
    }

    [Fact]
    public void Validation09DetectsIsolatedAndClosedBranchesWithoutBlockingEditing()
    {
        var view = new MainViewModel(new Dialogs(), TestServices.Projects());
        Assert.Empty(view.ConnectionIssues());
        view.AdoptForCapture(new SimulationProject("Circuito", new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 10, 4), RoutingDefinition.To("a")),
            new QueueNodeDefinition("a", new QueueDefinition(), RoutingDefinition.To("b")),
            new ProcessorNodeDefinition("b", new ProcessorDefinition(4), RoutingDefinition.To("a")),
            new SinkNodeDefinition("aislada")), new RunSettings(40)));
        var issues = view.ConnectionIssues().ToArray();
        Assert.Contains(issues, i => i.Id == "aislada" && i.Message.Contains("entrada"));
        Assert.Contains(issues, i => i.Id == "b" && i.Message.Contains("salida"));
        Assert.True(view.SelectNode("b"));
    }

    [Theory]
    [InlineData("reference")]
    [InlineData("ejemplo-cola-0")]
    [InlineData("ejemplo-cola-5")]
    [InlineData("prioridad-operarios")]
    [InlineData("manipulacion")]
    [InlineData("personas")]
    [InlineData("fluidos")]
    public async Task Validation09TemplatesMatchAfterRecoveryAndStep(string template)
    {
        var root = System.IO.Directory.CreateTempSubdirectory();
        try
        {
            var view = new MainViewModel(new Dialogs(), TestServices.Projects());
            await view.LoadTemplateAsync(template);
            Assert.Empty(view.ConnectionIssues());
            var original = new RunSession(view.Project);
            await original.RunAsync();
            Assert.Equal(RunSessionState.Finished, original.State);
            await view.AutosaveAsync(root.FullName);
            var restored = new RunSession(await TestServices.Projects().OpenAsync(Assert.Single(root.GetFiles()).FullName));
            await restored.StepAsync();
            await restored.RunAsync();
            Assert.Equal(RunSessionState.Finished, restored.State);
            Assert.True(original.Latest.CompletedCount > 0);
            if (template is "personas" or "fluidos") Assert.Equal(16, original.Latest.CompletedCount);
            Assert.Equal(original.Latest.CompletedCount, restored.Latest.CompletedCount);
            var ids = view.Project.Network.Nodes.Select(n => n.Id).ToArray();
            Assert.Equal(original.Indicators(ids).Select(c => c.Window), restored.Indicators(ids).Select(c => c.Window));
            var report = await restored.FinishAsync();
            var window = report.Experiment!.Replications[0].Window;
            Assert.Equal(window.Nodes, restored.Indicators(ids).Select(c => c.Window));
        }
        finally { root.Delete(true); }
    }

    [Theory]
    [InlineData("reference")]
    [InlineData("ejemplo-cola-0")]
    [InlineData("ejemplo-cola-5")]
    [InlineData("prioridad-operarios")]
    [InlineData("manipulacion")]
    [InlineData("personas")]
    [InlineData("fluidos")]
    public async Task RecoveryCopiesTemplatesWithoutOverwritingTheSource(string template)
    {
        var root = System.IO.Directory.CreateTempSubdirectory();
        try
        {
            var view = new MainViewModel(new Dialogs(), TestServices.Projects());
            await view.LoadTemplateAsync(template);
            Assert.True(view.HasUnsavedChanges);
            await view.AutosaveAsync(root.FullName);
            var path = Assert.Single(root.GetFiles()).FullName;
            var copy = new MainViewModel(new Dialogs(), TestServices.Projects());
            await copy.RecoverAsync(path);
            Assert.True(copy.HasUnsavedChanges);
            Assert.Equal(view.Project.Name, copy.Project.Name);
            Assert.False(await copy.ConfirmAbandonAsync());
            await copy.AutosaveAsync(root.FullName);
            Assert.Equal(2, root.GetFiles().Length);
            await copy.EndRecoveryAsync();
            Assert.Equal(path, Assert.Single(root.GetFiles()).FullName);
            await view.EndRecoveryAsync();
            Assert.Empty(root.GetFiles());
        }
        finally { root.Delete(true); }
    }

    [Fact]
    public async Task RecoveryIncludesPendingInspectorValuesWithoutApplyingThem()
    {
        var root = System.IO.Directory.CreateTempSubdirectory();
        try
        {
            var view = new MainViewModel(new Dialogs(), TestServices.Projects());
            Assert.True(view.SelectNode("entrada"));
            view.Inspector.Count = "17";
            await view.AutosaveAsync(root.FullName);
            var project = await TestServices.Projects().OpenAsync(Assert.Single(root.GetFiles()).FullName);
            Assert.Equal(17, project.Network.Nodes.OfType<SourceNodeDefinition>().Single().Source.Count);
            Assert.Equal(4, view.Project.Network.Nodes.OfType<SourceNodeDefinition>().Single().Source.Count);
            Assert.True(view.Inspector.IsDirty);
        }
        finally { root.Delete(true); }
    }

    [Fact]
    public async Task RecoveryRetainsValidSettingsWhenTheNextDraftIsInvalid()
    {
        var root = System.IO.Directory.CreateTempSubdirectory();
        try
        {
            var view = new MainViewModel(new Dialogs(), TestServices.Projects()) { Horizon = "80", AutoSaveEnabled = false };
            await view.AutosaveAsync(root.FullName);
            Assert.Empty(root.GetFiles());
            view.AutoSaveEnabled = true;
            await view.AutosaveAsync(root.FullName);
            view.Horizon = "abc";
            await view.AutosaveAsync(root.FullName);
            Assert.Contains("pendiente", view.BackupStatus);
            var project = await TestServices.Projects().OpenAsync(Assert.Single(root.GetFiles()).FullName);
            Assert.Equal(80, project.Run.Horizon);
            Assert.Equal(40, view.Project.Run.Horizon);
        }
        finally { root.Delete(true); }
    }

    [Fact]
    public void RecoveryAfterDistributionCanUndoAsOneStep()
    {
        var view = new MainViewModel(new Dialogs(), TestServices.Projects());
        view.MoveNode("maquina", new(220, 430));
        var before = view.Project.Layout!.Positions;
        view.SelectAllCommand.Execute(null);
        view.ArrangeSelection(horizontal: true, distribute: false);
        Assert.Single(view.Project.Layout!.Positions.Values.Select(p => p.Y).Distinct());
        view.UndoCommand.Execute(null);
        Assert.Equal(before, view.Project.Layout!.Positions);
        view.ArrangeSelection(horizontal: true, distribute: true);
        var xs = view.Project.Layout!.Positions.Values.Select(p => p.X).Order().ToArray();
        Assert.Equal(xs[1] - xs[0], xs[3] - xs[2], 6);
        view.UndoCommand.Execute(null);
        Assert.Equal(before, view.Project.Layout!.Positions);
    }

    [Fact]
    public async Task DashboardTemplatesUseCompleteIntervalsAndPreserveOtherTabs()
    {
        var view = new MainViewModel(new Dialogs(), TestServices.Projects());
        await view.RunForCaptureAsync();
        view.DashboardExpanded = true;
        view.CreateBoard("Producción", "Producción");
        var count = view.CardValues.Single(r => r.Card.Metric == "Count");
        Assert.Equal(RunSeries.Intervals, count.Samples.Length);
        Assert.Equal(4, count.Samples[^1]);
        Assert.True(count.Samples.SequenceEqual(count.Samples.Order()));
        Assert.Equal(360, view.CardValues.Single(r => r.Card.Metric == "Rate").Samples.Average(), 6);
        view.StyleCard(count.Card, DashboardChart.Histogram, 144);
        Assert.Equal(4, view.CardValues[0].Samples.Sum());
        view.CreateBoard("Recursos", "Recursos");
        Assert.Equal(.4, Assert.Single(Assert.Single(view.CardValues).Samples), 8);
        view.RenameBoard("Uso");
        Assert.Equal("Uso", view.ActiveBoard);
        view.CreateBoard("Colas", "Cuellos de botella");
        Assert.Contains(view.CardValues, r => r.Card.Metric == "Blocked");
        view.RemoveBoard();
        view.ActiveBoard = "Producción";
        Assert.Equal(144, view.CardValues[0].Card.Height);
        Assert.Equal(DashboardChart.Histogram, view.CardValues[0].Card.Chart);
        view.RestartCommand.Execute(null);
        Assert.All(view.CardValues, row => Assert.Empty(row.Samples));
    }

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
