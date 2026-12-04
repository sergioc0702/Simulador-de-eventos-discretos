using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class EntityTypeEditorTests
{
    private static MainViewModel Create() => new(new Dialogs(), TestServices.Projects());

    [Fact]
    public void Source_types_are_written_as_type_weight_pairs()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("entrada"));
        Assert.Equal("", vm.Inspector.EntityTypes);
        vm.Inspector.EntityTypes = " 1:3 ; 2 : 1 ";
        vm.ApplyCommand.Execute(null);
        var source = ((SourceNodeDefinition)vm.Project.Network.Nodes[0]).Source;
        Assert.Equal([new TypeShare(1, 3), new TypeShare(2, 1)], source.Types!);

        Assert.True(vm.SelectNode("entrada"));
        Assert.Equal("1:3; 2:1", vm.Inspector.EntityTypes);
    }

    [Theory]
    [InlineData("", null)]
    [InlineData("4", 4)]
    public void Empty_or_single_type_needs_no_weight(string text, int? expected)
    {
        var vm = Create();
        Assert.True(vm.SelectNode("entrada"));
        vm.Inspector.EntityTypes = text;
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        var types = ((SourceNodeDefinition)vm.Project.Network.Nodes[0]).Source.Types;
        Assert.Equal(expected, types is null ? null : Assert.Single(types).Type);
    }

    [Theory]
    [InlineData("0:1", "mayor o igual a 1")]
    [InlineData("1:1; 1:2", "repetido")]
    [InlineData("a:1", "Tipos de entidad")]
    [InlineData("1:0", "peso")]
    public void Invalid_source_types_are_reported_in_spanish(string text, string expected)
    {
        var vm = Create();
        Assert.True(vm.SelectNode("entrada"));
        vm.Inspector.EntityTypes = text;
        var before = vm.Project;
        vm.ApplyCommand.Execute(null);
        Assert.Same(before, vm.Project);
        Assert.True(vm.IsError);
        Assert.Contains(expected, vm.Status);
    }

    [Fact]
    public void Routes_carry_a_type_only_with_by_type_rule()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("cola"));
        vm.Inspector.RoutingChoice = vm.Inspector.RoutingOptions.Single(option => option.Value == RoutingRule.ByType);
        vm.Inspector.Routes[0].Type = "2";
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        var routing = vm.Project.Network.Nodes[1].Routing;
        Assert.Equal(RoutingRule.ByType, routing.Rule);
        Assert.Equal(2, Assert.Single(routing.Routes).Type);

        Assert.True(vm.SelectNode("cola"));
        Assert.Equal("2", vm.Inspector.Routes[0].Type);
        vm.Inspector.RoutingChoice = vm.Inspector.RoutingOptions.Single(option => option.Value == RoutingRule.Fixed);
        vm.ApplyCommand.Execute(null);
        Assert.Null(Assert.Single(vm.Project.Network.Nodes[1].Routing.Routes).Type);
    }

    [Fact]
    public void Machine_times_by_type_can_be_added_edited_and_removed()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.NewTimeType = "2";
        vm.Inspector.AddTypeTimeCommand.Execute(null);
        var added = Assert.Single(vm.Inspector.TypeTimes);
        Assert.Equal(2, added.Type);
        Assert.Equal("4", added.Editor.First);
        Assert.True(vm.Inspector.IsDirty);
        added.Editor.First = "9";
        vm.ApplyCommand.Execute(null);
        var processor = ((ProcessorNodeDefinition)vm.Project.Network.Nodes[2]).Processor;
        Assert.Equal([new TypeTime(2, 9)], processor.TimesByType!);

        Assert.True(vm.SelectNode("maquina"));
        Assert.Equal("9", Assert.Single(vm.Inspector.TypeTimes).Editor.First);
        vm.Inspector.TypeTimes[0].RemoveCommand.Execute(null);
        vm.ApplyCommand.Execute(null);
        Assert.Null(((ProcessorNodeDefinition)vm.Project.Network.Nodes[2]).Processor.TimesByType);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("x")]
    public void Invalid_new_time_type_is_not_added(string text)
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.NewTimeType = text;
        vm.Inspector.AddTypeTimeCommand.Execute(null);
        Assert.Empty(vm.Inspector.TypeTimes);
        Assert.Contains("entero mayor o igual a 1", vm.Inspector.TypeTimeError);
    }

    [Fact]
    public void A_type_cannot_get_two_machine_times()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.NewTimeType = "3";
        vm.Inspector.AddTypeTimeCommand.Execute(null);
        vm.Inspector.AddTypeTimeCommand.Execute(null);
        Assert.Single(vm.Inspector.TypeTimes);
        Assert.Contains("ya tiene", vm.Inspector.TypeTimeError);
    }

    [Fact]
    public async Task Results_list_each_type()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("entrada"));
        vm.Inspector.EntityTypes = "1:1; 2:1";
        vm.ApplyCommand.Execute(null);
        await vm.RunForCaptureAsync();
        Assert.NotEmpty(vm.Results.TypeRows);
        Assert.All(vm.Results.TypeRows, row => Assert.StartsWith("Tipo ", row.Type));
        Assert.Equal(4, vm.Results.TypeRows.Sum(row => int.Parse(row.Completed)));
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
