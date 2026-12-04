using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class ObservationTests
{
    private static MainViewModel Create() => new(new Dialogs(), TestServices.Projects());

    [Fact]
    public async Task Stop_at_pauses_the_plant_at_that_time()
    {
        var plain = Create();
        await plain.RunForCaptureAsync();
        var vm = Create();
        Assert.Equal("Máxima", vm.Speed.Label);
        vm.StopAt = "20,5";
        await vm.RunForCaptureAsync();
        Assert.True(vm.IsPaused);
        Assert.Contains("Parada en t = 20,5 s", vm.Status);
        Assert.Equal(20.5, vm.PlantSnapshot!.Time);
        Assert.Equal(20.5, vm.PlantMotion!.Time);
        Assert.Equal(20.5, vm.Results.Snapshot!.Time);
        await vm.RunForCaptureAsync(); // the stop is behind: runs to the horizon
        Assert.Equal(plain.Results.OutputsText, vm.Results.OutputsText);
        Assert.Equal(plain.Status, vm.Status);
        Assert.Equal(40, vm.PlantSnapshot!.Time);
    }

    [Fact]
    public async Task An_invalid_stop_time_is_explained()
    {
        var vm = Create();
        vm.StopAt = "pronto";
        await vm.RunForCaptureAsync();
        Assert.True(vm.IsError);
        Assert.Contains("Parar en", vm.Status);
        Assert.Null(vm.PlantSnapshot);
    }

    [Theory]
    [InlineData("1000×")]
    [InlineData("Máxima, sin gráficos")]
    public async Task Any_speed_gives_the_same_result(string speed)
    {
        var plain = Create();
        await plain.RunForCaptureAsync();
        var vm = Create();
        vm.Speed = vm.SpeedOptions.Single(option => option.Label == speed);
        await vm.RunForCaptureAsync();
        Assert.Equal(plain.Results.OutputsText, vm.Results.OutputsText);
        Assert.Equal(plain.Results.ResidenceText, vm.Results.ResidenceText);
        Assert.Equal(40, vm.PlantMotion!.Time);
    }

    [Fact]
    public async Task Editing_clears_the_plant_picture()
    {
        var vm = Create();
        await vm.StepForCaptureAsync();
        Assert.NotNull(vm.PlantSnapshot);
        vm.Horizon = "60";
        Assert.Null(vm.PlantSnapshot);
        Assert.Null(vm.PlantMotion);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
