using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class AssemblySplitEditorTests
{
    private static MainViewModel Create() => new(new Dialogs(), TestServices.Projects());
    private static ProcessorDefinition Machine(MainViewModel vm) => ((ProcessorNodeDefinition)vm.Project.Network.Nodes[2]).Processor;

    [Fact]
    public void Moving_an_output_keeps_its_weight_and_updates_the_port_numbers()
    {
        var inspector = Create().Inspector;
        inspector.Load(new ProcessorNodeDefinition("m", new ProcessorDefinition(1),
            new RoutingDefinition(RoutingRule.Weighted, new RouteDefinition("a", 7), new RouteDefinition("b", 3))));
        inspector.SelectedRoute = inspector.Routes[1];
        inspector.MoveRouteUp.Execute(null);
        Assert.Equal(1, inspector.Routes[0].Number);
        Assert.Equal("b", inspector.Routes[0].TargetId);
        Assert.Equal(3, inspector.Build()!.Routing.Routes[0].Weight);
        Assert.True(inspector.IsDirty);
    }

    [Fact]
    public void Moving_a_stage_keeps_its_settings_and_changes_the_cycle_order()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        var inspector = vm.Inspector;
        inspector.AddStageCommand.Execute(null);
        inspector.AddStageCommand.Execute(null);
        inspector.Stages[1].Automatic = true;
        inspector.Stages[1].MoveUp.Execute(null);
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.True(Machine(vm).Stages[0].Automatic);
        Assert.Equal("Etapa 2", Machine(vm).Stages[0].Name);
    }

    [Fact]
    public void Separate_destinations_can_be_reversed_in_the_inspector()
    {
        var inspector = Create().Inspector;
        inspector.Load(new ProcessorNodeDefinition("abrir", new ProcessorDefinition(1)
            { Split = new SplitDefinition(1) { UnpackContainer = true } },
            new RoutingDefinition(RoutingRule.RoundRobin, new RouteDefinition("a"), new RouteDefinition("b"))));
        inspector.SeparateOutputs = true;
        inspector.SwapOutputsCommand.Execute(null);
        var node = Assert.IsType<ProcessorNodeDefinition>(inspector.Build());
        Assert.Equal(RoutingRule.ByOutput, node.Routing.Rule);
        Assert.Equal("b", node.Routing.Routes[0].TargetId);
        Assert.Equal("a", node.Routing.Routes[1].TargetId);
    }

    [Theory]
    [InlineData("1:1; 2:4", "1:1; 2:4")]
    [InlineData(" 2 ; 1 : 3 ", "2:1; 1:3")]
    public void Assembly_is_written_and_read_back(string recipe, string shown)
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        Assert.False(vm.Inspector.HasAssembly);
        vm.Inspector.HasAssembly = true;
        vm.Inspector.AssemblyRecipe = recipe;
        vm.Inspector.AssemblyOutput = "3";
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        var expected = recipe.StartsWith("1")
            ? new AssemblyDefinition(3, new PartCount(1, 1), new PartCount(2, 4))
            : new AssemblyDefinition(3, new PartCount(2, 1), new PartCount(1, 3));
        Assert.Equal(expected, Machine(vm).Assembly);

        Assert.True(vm.SelectNode("maquina"));
        Assert.True(vm.Inspector.HasAssembly);
        Assert.Equal(shown, vm.Inspector.AssemblyRecipe);
        Assert.Equal("3", vm.Inspector.AssemblyOutput);
        vm.Inspector.HasAssembly = false;
        vm.ApplyCommand.Execute(null);
        Assert.Null(Machine(vm).Assembly);
    }

    [Theory]
    [InlineData("12", "", 12, null)]
    [InlineData("3", "5", 3, 5)]
    public void Split_is_written_and_read_back(string count, string output, int expectedCount, int? expectedType)
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.HasSplit = true;
        vm.Inspector.SplitCount = count;
        vm.Inspector.SplitOutput = output;
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal(new SplitDefinition(expectedCount, expectedType), Machine(vm).Split);

        Assert.True(vm.SelectNode("maquina"));
        Assert.True(vm.Inspector.HasSplit);
        Assert.Equal(count, vm.Inspector.SplitCount);
        Assert.Equal(output, vm.Inspector.SplitOutput);
    }

    [Fact]
    public void The_inspector_remembers_stages_pack_and_unpack()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.AddStageCommand.Execute(null);
        var stage = Assert.Single(vm.Inspector.Stages);
        stage.Name = "Inspección";
        stage.Time.First = "2,5";
        vm.Inspector.HasAssembly = true;
        vm.Inspector.PackIntoContainer = true;
        vm.Inspector.AssemblyRecipe = "1:4; 2:1";
        vm.Inspector.AssemblyOutput = "2";
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.True(Machine(vm).Assembly!.PackIntoContainer);
        Assert.Equal(new ProcessingStage("Inspección", new ConstantDistribution(2.5)), Assert.Single(Machine(vm).Stages));

        Assert.True(vm.SelectNode("maquina"));
        Assert.Equal("Inspección", Assert.Single(vm.Inspector.Stages).Name);
        Assert.True(vm.Inspector.PackIntoContainer);
        vm.Inspector.HasSplit = true;
        vm.Inspector.UnpackContainer = true;
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Null(Machine(vm).Assembly);
        Assert.True(Machine(vm).Split!.UnpackContainer);
    }

    [Fact]
    public void Batch_assembly_and_split_exclude_each_other()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.HasBatch = true;
        vm.Inspector.HasAssembly = true;
        Assert.False(vm.Inspector.HasBatch);
        vm.Inspector.HasSplit = true;
        Assert.False(vm.Inspector.HasAssembly);
        vm.Inspector.HasBatch = true;
        Assert.False(vm.Inspector.HasSplit);
        Assert.True(vm.Inspector.HasBatch);
    }

    [Theory]
    [InlineData(true, "", "3", "Receta")]
    [InlineData(true, "1:0", "3", "Receta")]
    [InlineData(true, "1:x", "3", "Receta")]
    [InlineData(true, "1:1:1", "3", "Receta")]
    [InlineData(true, "1:1; 1:2", "3", "repetido")]
    [InlineData(true, "0:1", "3", "Receta")]
    [InlineData(true, "1:1", "0", "Tipo resultante")]
    [InlineData(true, "1:1", "", "Tipo resultante")]
    [InlineData(false, "0", "", "Piezas que salen")]
    [InlineData(false, "x", "", "Piezas que salen")]
    [InlineData(false, "2", "x", "Tipo resultante")]
    public void Invalid_values_are_explained_in_spanish(bool assembly, string first, string output, string expected)
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        if (assembly)
        {
            vm.Inspector.HasAssembly = true;
            vm.Inspector.AssemblyRecipe = first;
            vm.Inspector.AssemblyOutput = output;
        }
        else
        {
            vm.Inspector.HasSplit = true;
            vm.Inspector.SplitCount = first;
            vm.Inspector.SplitOutput = output;
        }
        var before = vm.Project;
        vm.ApplyCommand.Execute(null);
        Assert.Same(before, vm.Project);
        Assert.Contains(expected, vm.Status);
    }

    [Fact]
    public async Task Assembling_machine_is_reported_as_collecting_parts()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.HasAssembly = true;
        vm.Inspector.AssemblyRecipe = "1:8";
        vm.Inspector.AssemblyOutput = "2";
        vm.ApplyCommand.Execute(null);
        await vm.RunForCaptureAsync();
        // Only four entities ever arrive, so the recipe of eight never completes.
        var machine = vm.Results.Rows.Single(row => row.Element == "maquina");
        Assert.Equal("Juntando piezas", machine.State);
        Assert.Equal(4, machine.Content);
    }

    [Fact]
    public async Task Types_table_shows_consumed_entities()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.HasSplit = true;
        vm.Inspector.SplitCount = "3";
        vm.Inspector.SplitOutput = "2";
        vm.ApplyCommand.Execute(null);
        await vm.RunForCaptureAsync();
        var types = vm.Results.TypeRows.ToDictionary(row => row.Type);
        Assert.Equal(("4", "4", "0"), (types["Tipo 1"].Created, types["Tipo 1"].Consumed, types["Tipo 1"].Completed));
        Assert.Equal(("12", "0", "12"), (types["Tipo 2"].Created, types["Tipo 2"].Consumed, types["Tipo 2"].Completed));
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
