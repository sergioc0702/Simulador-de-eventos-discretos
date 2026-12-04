using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class BatchEditorTests
{
    private static MainViewModel Create() => new(new Dialogs(), TestServices.Projects());
    private static ProcessorDefinition Machine(MainViewModel vm) => ((ProcessorNodeDefinition)vm.Project.Network.Nodes[2]).Processor;

    [Theory]
    [InlineData("4", "", 4, null)]
    [InlineData("3", "12,5", 3, 12.5)]
    public void Batch_is_written_and_read_back(string size, string maxWait, int expectedSize, double? expectedWait)
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        Assert.False(vm.Inspector.HasBatch);
        vm.Inspector.HasBatch = true;
        vm.Inspector.BatchSize = size;
        vm.Inspector.BatchMaxWait = maxWait;
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal(new BatchDefinition(expectedSize, expectedWait), Machine(vm).Batch);

        Assert.True(vm.SelectNode("maquina"));
        Assert.True(vm.Inspector.HasBatch);
        Assert.Equal(size, vm.Inspector.BatchSize);
        vm.Inspector.HasBatch = false;
        vm.ApplyCommand.Execute(null);
        Assert.Null(Machine(vm).Batch);
    }

    [Theory]
    [InlineData("0", "", "Piezas por lote")]
    [InlineData("x", "", "Piezas por lote")]
    [InlineData("2", "-3", "Espera máxima")]
    public void Invalid_batch_values_are_explained_in_spanish(string size, string maxWait, string expected)
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.HasBatch = true;
        vm.Inspector.BatchSize = size;
        vm.Inspector.BatchMaxWait = maxWait;
        var before = vm.Project;
        vm.ApplyCommand.Execute(null);
        Assert.Same(before, vm.Project);
        Assert.Contains(expected, vm.Status);
    }

    [Fact]
    public async Task Collecting_machine_is_reported_as_such()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.HasBatch = true;
        vm.Inspector.BatchSize = "8";
        vm.ApplyCommand.Execute(null);
        await vm.RunForCaptureAsync();
        // Only four entities ever arrive, so the batch of eight never completes.
        var machine = vm.Results.Rows.Single(row => row.Element == "maquina");
        Assert.Equal("Juntando lote", machine.State);
        Assert.Equal(4, machine.Content);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
