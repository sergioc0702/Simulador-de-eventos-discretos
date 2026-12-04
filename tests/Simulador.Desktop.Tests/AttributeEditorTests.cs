using System.Windows.Media;
using Simulador.Desktop.Controls;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class AttributeEditorTests
{
    private static MainViewModel Create() => new(new Dialogs(), TestServices.Projects());
    private static SourceDefinition Source(MainViewModel vm) => ((SourceNodeDefinition)vm.Project.Network.Nodes[0]).Source;
    private static ProcessorDefinition Machine(MainViewModel vm) => ((ProcessorNodeDefinition)vm.Project.Network.Nodes[2]).Processor;

    /// <summary>Gives every part of «entrada» a weight, uniform between 5 and 10.</summary>
    private static void Weigh(MainViewModel vm)
    {
        Assert.True(vm.SelectNode("entrada"));
        vm.Inspector.NewAttributeName = "peso";
        vm.Inspector.AddAttributeCommand.Execute(null);
        var weight = vm.Inspector.Attributes.Single();
        weight.Editor.Type = weight.Editor.TypeOptions.Single(option => option.Value == DistributionType.Uniform);
        weight.Editor.First = "5";
        weight.Editor.Second = "10";
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
    }

    [Fact]
    public void Product_types_are_set_in_the_project_and_can_be_undone()
    {
        var vm = Create();
        Assert.Equal("", vm.ProductTypes);
        vm.ProductTypes = "2 Tuerca #1F6FB2 prioridad 1\n1 Tornillo rojo";
        Assert.True(vm.HasUnsavedChanges);
        vm.ApplyProjectCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal([new EntityTypeDefinition(1, "Tornillo") { Color = "#B03A2E" }, new EntityTypeDefinition(2, "Tuerca") { Color = "#1F6FB2", Priority = 1 }],
            vm.Project.Network.Types);
        Assert.Equal($"1 Tornillo rojo{Environment.NewLine}2 Tuerca azul prioridad 1", vm.ProductTypes);

        vm.UndoCommand.Execute(null);
        Assert.Empty(vm.Project.Network.Types);
        Assert.Equal("", vm.ProductTypes);
    }

    [Fact]
    public void Invalid_product_types_are_explained_and_nothing_changes()
    {
        var vm = Create();
        vm.ProductTypes = "1 Tornillo; 1 Tuerca";
        vm.ApplyProjectCommand.Execute(null);
        Assert.True(vm.IsError);
        Assert.StartsWith("Tipos de producto: el tipo 1 está dos veces", vm.Status);
        Assert.Empty(vm.Project.Network.Types);
    }

    [Fact]
    public void A_source_gives_attributes_with_a_distribution_and_an_optional_type()
    {
        var vm = Create();
        Weigh(vm);
        vm.Inspector.NewAttributeName = "largo";
        vm.Inspector.AddAttributeCommand.Execute(null);
        var length = vm.Inspector.Attributes.Single(attribute => attribute.Name == "largo");
        length.Type = "2";
        length.Editor.First = "3";
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal([new AttributeAssignment("peso", new UniformDistribution(5, 10)), new AttributeAssignment("largo", 3) { Type = 2 }],
            Source(vm).Attributes!);

        Assert.True(vm.SelectNode("cola"));
        Assert.True(vm.SelectNode("entrada"));
        Assert.Equal(["peso", "largo"], vm.Inspector.Attributes.Select(attribute => attribute.Name));
        Assert.Equal(("", "2", "3"), (vm.Inspector.Attributes[0].Type, vm.Inspector.Attributes[1].Type, vm.Inspector.Attributes[1].Editor.First));
        vm.Inspector.Attributes[0].RemoveCommand.Execute(null);
        vm.Inspector.Attributes[0].RemoveCommand.Execute(null);
        vm.ApplyCommand.Execute(null);
        Assert.Null(Source(vm).Attributes);
    }

    [Theory]
    [InlineData("1peso", "empieza con una letra")]
    [InlineData("peso neto", "empieza con una letra")]
    [InlineData("", "empieza con una letra")]
    public void Invalid_attribute_names_are_not_added(string name, string expected)
    {
        var vm = Create();
        Assert.True(vm.SelectNode("entrada"));
        vm.Inspector.NewAttributeName = name;
        vm.Inspector.AddAttributeCommand.Execute(null);
        Assert.Empty(vm.Inspector.Attributes);
        Assert.Contains(expected, vm.Inspector.AttributeError);
    }

    [Fact]
    public void An_attribute_given_twice_to_the_same_parts_is_reported()
    {
        var vm = Create();
        Weigh(vm);
        vm.Inspector.NewAttributeName = "peso";
        vm.Inspector.AddAttributeCommand.Execute(null);
        Assert.Equal(2, vm.Inspector.Attributes.Count);
        vm.ApplyCommand.Execute(null);
        Assert.True(vm.IsError);
        Assert.Contains("Atributos: «peso» está dos veces para las mismas piezas", vm.Status);
        vm.Inspector.Attributes[1].Type = "2";
        vm.ApplyCommand.Execute(null);
        Assert.Equal([null, 2], Source(vm).Attributes!.Select(attribute => attribute.Type));
    }

    [Fact]
    public void Routes_carry_a_condition_only_with_the_by_attribute_rule()
    {
        var vm = Create();
        Weigh(vm);
        vm.Connect("cola", "salida");
        Assert.True(vm.SelectNode("cola"));
        Assert.False(vm.Inspector.IsByAttribute);
        vm.Inspector.RoutingChoice = vm.Inspector.RoutingOptions.Single(option => option.Value == RoutingRule.ByAttribute);
        Assert.Equal("Según atributo", vm.Inspector.RoutingChoice.Label);
        Assert.True(vm.Inspector.IsByAttribute);
        vm.Inspector.Routes[0].Condition = "peso >= 7,5";
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        var routing = vm.Project.Network.Nodes[1].Routing;
        Assert.Equal(RoutingRule.ByAttribute, routing.Rule);
        Assert.Equal([new AttributeCondition("peso", Comparison.GreaterOrEqual, 7.5), null], routing.Routes.Select(route => route.Condition));

        Assert.True(vm.SelectNode("entrada"));
        Assert.True(vm.SelectNode("cola"));
        Assert.Equal(["peso ≥ 7.5", ""], vm.Inspector.Routes.Select(route => route.Condition));
        vm.Inspector.RoutingChoice = vm.Inspector.RoutingOptions.Single(option => option.Value == RoutingRule.RoundRobin);
        vm.ApplyCommand.Execute(null);
        Assert.All(vm.Project.Network.Nodes[1].Routing.Routes, route => Assert.Null(route.Condition));
    }

    [Theory]
    [InlineData("peso > diez", "x", "Condición de la conexión a maquina: El atributo «diez» no existe")]
    [InlineData("", "", "Según atributo: solo una conexión puede quedar sin condición")]
    public void Invalid_conditions_are_explained(string first, string second, string expected)
    {
        var vm = Create();
        Weigh(vm);
        vm.Connect("cola", "salida");
        Assert.True(vm.SelectNode("cola"));
        vm.Inspector.RoutingChoice = vm.Inspector.RoutingOptions.Single(option => option.Value == RoutingRule.ByAttribute);
        vm.Inspector.Routes[0].Condition = first;
        vm.Inspector.Routes[1].Condition = second == "x" ? "peso < 1" : second;
        vm.ApplyCommand.Execute(null);
        Assert.True(vm.IsError);
        Assert.StartsWith(expected, vm.Status);
    }

    [Fact]
    public void A_machine_can_multiply_its_time_by_an_attribute()
    {
        var vm = Create();
        Weigh(vm);
        Assert.True(vm.SelectNode("maquina"));
        Assert.Equal(["peso"], vm.Inspector.KnownAttributes);
        Assert.False(vm.Inspector.HasTimeAttribute);
        vm.Inspector.HasTimeAttribute = true;
        vm.Inspector.TimeAttribute = "peso";
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal("peso", Machine(vm).TimeAttribute);

        Assert.True(vm.SelectNode("cola"));
        Assert.True(vm.SelectNode("maquina"));
        Assert.Equal((true, "peso"), (vm.Inspector.HasTimeAttribute, vm.Inspector.TimeAttribute));
        vm.Inspector.TimeAttribute = "1x";
        vm.ApplyCommand.Execute(null);
        Assert.True(vm.IsError);
        Assert.StartsWith("Multiplicar el tiempo por: ", vm.Status);
        vm.Inspector.HasTimeAttribute = false;
        vm.ApplyCommand.Execute(null);
        Assert.Null(Machine(vm).TimeAttribute);
    }

    [Fact]
    public async Task A_misspelt_attribute_stops_the_run_with_a_clear_message()
    {
        var vm = Create();
        Weigh(vm);
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.HasTimeAttribute = true;
        vm.Inspector.TimeAttribute = "pso";
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        await vm.RunForCaptureAsync();
        Assert.True(vm.IsError);
        Assert.Contains("maquina: ninguna entrada ni bloque Asignar fija el atributo «pso».", vm.Status);
    }

    [Fact]
    public async Task Results_name_the_types_of_the_catalog()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("entrada"));
        vm.Inspector.EntityTypes = "1:1; 2:1";
        vm.ApplyCommand.Execute(null);
        vm.ProductTypes = "1 Tornillo";
        vm.ApplyProjectCommand.Execute(null);
        await vm.RunForCaptureAsync();
        Assert.Equal(["1 · Tornillo", "Tipo 2"], vm.Results.TypeRows.Select(row => row.Type));
    }

    [Fact]
    public void Types_with_a_colour_get_their_own_brush()
    {
        var brushes = PartColors.From([new EntityTypeDefinition(1, "Tornillo") { Color = "#B03A2E" }, new EntityTypeDefinition(2, "Tuerca")]);
        var brush = Assert.IsType<SolidColorBrush>(brushes[1]);
        Assert.Equal(Color.FromRgb(0xB0, 0x3A, 0x2E), brush.Color);
        Assert.True(brush.IsFrozen);
        Assert.False(brushes.ContainsKey(2));
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
