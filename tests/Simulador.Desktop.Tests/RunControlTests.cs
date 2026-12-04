using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class RunControlTests
{
    private static MainViewModel Create() => new(new Dialogs(), TestServices.Projects());

    [Fact]
    public async Task Steps_pause_the_plant_and_continuing_gives_the_same_result()
    {
        var plain = Create();
        await plain.RunForCaptureAsync();
        var vm = Create();
        Assert.False(vm.RestartCommand.CanExecute(null));
        await vm.StepForCaptureAsync();
        Assert.True(vm.IsRunMode);
        Assert.True(vm.IsPaused);
        Assert.False(vm.IsBusy);
        Assert.Equal("Continuar", vm.RunLabel);
        Assert.StartsWith("t = 0 de 40 s · 1 evento", vm.ClockText);
        Assert.Equal(1, vm.Results.Snapshot!.CreatedCount);
        Assert.Contains("Evento 1", vm.Status);
        while (vm.Results.Snapshot!.Time < 12) await vm.StepForCaptureAsync();
        Assert.Equal(2, vm.Results.Snapshot.CreatedCount);
        await vm.RunForCaptureAsync();
        Assert.False(vm.IsPaused);
        Assert.Equal("Ejecutar", vm.RunLabel);
        Assert.Equal(1, vm.RunProgress);
        Assert.Equal(plain.Results.OutputsText, vm.Results.OutputsText);
        Assert.Equal(plain.Results.ResidenceText, vm.Results.ResidenceText);
        Assert.Equal(plain.Status, vm.Status);
    }

    [Fact]
    public async Task Restart_goes_back_to_zero()
    {
        var vm = Create();
        await vm.RunForCaptureAsync();
        Assert.True(vm.RestartCommand.CanExecute(null));
        vm.RestartCommand.Execute(null);
        Assert.Equal(0, vm.Results.Snapshot!.Time);
        Assert.Equal(0, vm.Results.Snapshot.CreatedCount);
        Assert.Equal(0, vm.RunProgress);
        Assert.Contains("t = 0", vm.Status);
        await vm.StepForCaptureAsync();
        Assert.StartsWith("t = 0 de 40 s · 1 evento", vm.ClockText);
    }

    [Fact]
    public async Task Editing_while_paused_discards_the_run()
    {
        var vm = Create();
        for (var i = 0; i < 5; i++) await vm.StepForCaptureAsync();
        vm.Mode = EditorMode.Build;
        Assert.True(vm.IsPaused); // looking does not discard
        vm.MoveNode("maquina", new(40, 20));
        Assert.True(vm.IsPaused); // without transporters the layout does not change the run
        Assert.NotNull(vm.Results.Snapshot);
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.ProcessingTime = "6";
        Assert.False(vm.IsPaused);
        Assert.Null(vm.Results.Snapshot);
        Assert.Equal("Ejecutar", vm.RunLabel);
        await vm.StepForCaptureAsync();
        Assert.StartsWith("t = 0 de 40 s · 1 evento", vm.ClockText);
        vm.Horizon = "50";
        Assert.False(vm.IsPaused);
    }

    [Fact]
    public async Task Moving_discards_the_run_when_transporters_use_the_distances()
    {
        var vm = Create();
        vm.AddNode(Simulador.Model.FlowNodeKind.Transporters, new(20, 14));
        Assert.True(vm.SelectNode("cola"));
        vm.Inspector.UsesTransporter = true;
        vm.ApplyCommand.Execute(null);
        await vm.StepForCaptureAsync();
        Assert.True(vm.IsPaused);
        vm.Mode = EditorMode.Build;
        vm.MoveNode("maquina", new(40, 20));
        Assert.False(vm.IsPaused);
        Assert.Null(vm.Results.Snapshot);
    }

    [Fact]
    public async Task Pause_stops_a_long_run_between_events()
    {
        var vm = Create();
        vm.Horizon = "100000000";
        vm.ApplyProjectCommand.Execute(null);
        vm.SelectNode("entrada");
        vm.Inspector.Count = "100000000";
        vm.ApplyCommand.Execute(null);
        var running = vm.RunForCaptureAsync();
        Assert.True(vm.IsRunning);
        Assert.False(vm.StepCommand.CanExecute(null));
        await Task.Delay(50);
        vm.PauseCommand.Execute(null);
        await running;
        Assert.False(vm.IsBusy);
        Assert.True(vm.IsPaused);
        Assert.Contains("En pausa", vm.Status);
        Assert.True(vm.Results.Snapshot!.Time is > 0 and < 100000000);
        Assert.True(vm.StepCommand.CanExecute(null));
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
