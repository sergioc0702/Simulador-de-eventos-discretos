using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class SavedExperimentsTests
{
    [Fact]
    public async Task Saving_and_rerunning_use_the_frozen_design_and_preserve_the_active_model()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects()) { Replications = "3", Seed = "11" };
        var panel = vm.SavedExperiments;
        panel.Name = "Turno";
        panel.SaveCommand.Execute(null);
        Assert.Equal(3, panel.Selected!.Design.Run.Replications);
        Assert.Empty(panel.Rows);

        vm.Horizon = "5";
        vm.ApplyProjectCommand.Execute(null);
        await panel.RunAsync();

        Assert.Equal(5, vm.Project.Run.Horizon);
        Assert.Equal(new[] { 11, 12, 13 }, panel.Rows.Select(row => row.Seed));
        Assert.All(panel.Rows, row => Assert.Equal(4, row.Completed));
        var saved = Assert.Single(vm.Project.Experiments);
        Assert.Equal(3, saved.Results.Count);
        Assert.True(vm.HasUnsavedChanges);
        Assert.False(vm.Results.HasResult);
        Assert.True(panel.ResultDetails?.HasSeries);
        Assert.Equal(40, panel.ResultDetails?.Snapshot?.Time);
        Assert.Contains(panel.ResultDetails!.Rows, row => row.Element == "maquina");

        await panel.RunAsync();
        Assert.Equal(saved.Results.Select(row => (row.Seed, row.Completed, row.MeanTimeInSystem)),
            panel.Selected!.Results.Select(row => (row.Seed, row.Completed, row.MeanTimeInSystem)));
        panel.RemoveCommand.Execute(null);
        Assert.Empty(panel.Items);
        vm.UndoCommand.Execute(null);
        Assert.Equal("Turno", Assert.Single(panel.Items).Name);
    }

    [Fact]
    public async Task Cancelling_a_repeat_keeps_the_last_complete_rows()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        var panel = vm.SavedExperiments;
        panel.Name = "Turno";
        panel.SaveCommand.Execute(null);
        await panel.RunAsync();
        var previous = panel.Selected;
        Assert.NotEmpty(panel.Rows);
        vm.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(vm.IsRunning) && vm.IsRunning)
                vm.PauseCommand.Execute(null);
        };
        await panel.RunAsync();
        Assert.Same(previous, panel.Selected);
        Assert.False(vm.IsBusy);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Discard;
    }
}
