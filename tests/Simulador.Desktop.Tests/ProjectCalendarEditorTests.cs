using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class ProjectCalendarEditorTests
{
    [Fact]
    public async Task The_run_settings_show_calendar_dates_and_accept_duration_units()
    {
        var view = new MainViewModel(new Dialogs(), TestServices.Projects());
        view.Horizon = "7 d";
        view.CalendarStart = "2026-11-12 08:00 -05:00";
        view.CalendarHolidays = "2026-11-12";
        view.CalendarShifts = "Día | maquina | jue 08:00-16:00; vie 08:00-16:00 | pausa";
        view.ApplyProjectCommand.Execute(null);
        Assert.False(view.IsError, view.Status);
        Assert.Equal(7 * 86400, view.Project.Run.Horizon);
        Assert.Contains("maquina", Assert.Single(view.Project.Run.Calendar!.Shifts).Machines);
        Assert.Equal("12/11/2026 08:00 → 19/11/2026 08:00", view.CalendarRange);
        await view.RunForCaptureAsync();
        Assert.False(view.IsError, view.Status);
        Assert.Contains("19/11/2026 08:00", view.ClockText);
    }

    [Fact]
    public void Deleting_a_machine_updates_its_calendar_and_undo_restores_the_assignment()
    {
        var view = new MainViewModel(new Dialogs(), TestServices.Projects());
        view.CalendarStart = "2026-11-12 08:00 -05:00";
        view.CalendarShifts = "Día | maquina | jue 08:00-16:00 | termina";
        view.ApplyProjectCommand.Execute(null);
        Assert.False(view.IsError, view.Status);
        Assert.True(view.SelectNode("maquina"));
        view.DeleteCommand.Execute(null);
        Assert.Empty(view.CalendarShifts);
        Assert.Empty(view.Project.Run.Calendar!.Shifts);
        view.UndoCommand.Execute(null);
        Assert.Contains("maquina", view.CalendarShifts);
        Assert.Equal("maquina", Assert.Single(Assert.Single(view.Project.Run.Calendar!.Shifts).Machines));
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
