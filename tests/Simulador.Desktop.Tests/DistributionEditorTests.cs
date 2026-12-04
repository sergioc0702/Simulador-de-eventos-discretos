using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class DistributionEditorTests
{
    public static TheoryData<Distribution> AllKinds() =>
    [
        new ConstantDistribution(2.5),
        new UniformDistribution(1, 3),
        new ExponentialDistribution(1.25),
        new TriangularDistribution(1, 2, 6),
        new NormalDistribution(4, 0.5),
        new EmpiricalDistribution(new EmpiricalPoint(2, 1), new EmpiricalPoint(5, 3))
    ];

    [Theory]
    [MemberData(nameof(AllKinds))]
    public void Load_then_build_returns_the_same_distribution(Distribution distribution)
    {
        var editor = new DistributionEditorViewModel();
        editor.Load(distribution);
        Assert.Equal(distribution, editor.Build("Tiempo"));
    }

    [Fact]
    public void Changing_type_suggests_valid_parameters_around_the_current_value()
    {
        var editor = new DistributionEditorViewModel();
        editor.Load(new ConstantDistribution(4));
        editor.Type = editor.TypeOptions.Single(option => option.Value == DistributionType.Triangular);
        Assert.Equal(new TriangularDistribution(2, 4, 6), editor.Build("Tiempo"));
        Assert.True(editor.ShowThird);
        Assert.Equal("Más probable (s)", editor.SecondLabel);

        editor.Type = editor.TypeOptions.Single(option => option.Value == DistributionType.Exponential);
        Assert.Equal(new ExponentialDistribution(4), editor.Build("Tiempo"));
        Assert.False(editor.ShowSecond);
    }

    [Fact]
    public void ApplyingPropertiesDoesNotReloadUnchangedDistributionFields()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.ProcessingTime = "12";
        var changes = new List<string?>();
        foreach (var editor in new[] { vm.Inspector.Service, vm.Inspector.Arrival, vm.Inspector.Failures,
                     vm.Inspector.Repair, vm.Inspector.SetupTime, vm.Inspector.MinimumStay })
            editor.PropertyChanged += (_, args) => changes.Add(args.PropertyName);

        vm.ApplyCommand.Execute(null);

        Assert.False(vm.IsError, vm.Status);
        Assert.False(vm.Inspector.IsDirty);
        Assert.Equal(new ConstantDistribution(12), vm.Inspector.Service.Build("Tiempo"));
        Assert.Empty(changes);
    }

    [Theory]
    [InlineData(DistributionType.Uniform, "5", "1", "", "", "mínimo no puede ser mayor")]
    [InlineData(DistributionType.Exponential, "0", "", "", "", "mayor que cero")]
    [InlineData(DistributionType.Triangular, "1", "5", "3", "", "mínimo ≤ más probable ≤ máximo")]
    [InlineData(DistributionType.Normal, "0", "1", "", "", "mayor que cero")]
    [InlineData(DistributionType.Normal, "2", "-1", "", "", "desviación estándar")]
    [InlineData(DistributionType.Empirical, "", "", "", "2-1", "valor:peso")]
    [InlineData(DistributionType.Empirical, "", "", "", "2:0", "peso debe ser mayor que cero")]
    [InlineData(DistributionType.Empirical, "", "", "", "", "valor:peso")]
    public void Invalid_parameters_explain_the_problem_in_spanish(DistributionType type, string first, string second,
        string third, string points, string expected)
    {
        var editor = new DistributionEditorViewModel();
        editor.Type = editor.TypeOptions.Single(option => option.Value == type);
        (editor.First, editor.Second, editor.Third, editor.Points) = (first, second, third, points);
        var error = Assert.Throws<ArgumentException>(() => editor.Build("Tiempo de proceso"));
        Assert.Contains(expected, error.Message);
        Assert.StartsWith("Tiempo de proceso", error.Message);
    }

    [Fact]
    public void Empirical_accepts_decimal_comma_and_extra_spaces()
    {
        var editor = new DistributionEditorViewModel();
        editor.Type = editor.TypeOptions.Single(option => option.Value == DistributionType.Empirical);
        editor.Points = " 1,5 : 2 ;3:1 ; ";
        Assert.Equal(new EmpiricalDistribution(new EmpiricalPoint(1.5, 2), new EmpiricalPoint(3, 1)), editor.Build("Tiempo"));
    }

    [Fact]
    public async Task Inspector_applies_a_distribution_that_undo_restores_and_the_run_uses()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.Service.Type = vm.Inspector.Service.TypeOptions.Single(option => option.Value == DistributionType.Uniform);
        Assert.True(vm.Inspector.IsDirty);
        vm.ApplyCommand.Execute(null);
        Assert.Equal(new UniformDistribution(2, 6), ((ProcessorNodeDefinition)vm.Project.Network.Nodes[2]).Processor.ProcessingTime);

        await vm.RunForCaptureAsync();
        Assert.Equal(4, vm.Results.Snapshot!.CompletedCount);
        Assert.NotEqual(4, vm.Results.Snapshot.Statistics.MeanCompletedTimeInSystem);

        vm.UndoCommand.Execute(null);
        Assert.Equal(new ConstantDistribution(4), ((ProcessorNodeDefinition)vm.Project.Network.Nodes[2]).Processor.ProcessingTime);
        Assert.True(vm.SelectNode("maquina"));
        Assert.Equal(DistributionType.Constant, vm.Inspector.Service.Type.Value);
        Assert.Equal("4", vm.Inspector.ProcessingTime);
    }

    [Fact]
    public void Inspector_reports_invalid_distribution_without_changing_the_project()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        Assert.True(vm.SelectNode("entrada"));
        vm.Inspector.Arrival.Type = vm.Inspector.Arrival.TypeOptions.Single(option => option.Value == DistributionType.Exponential);
        vm.Inspector.Arrival.First = "0";
        var before = vm.Project;
        vm.ApplyCommand.Execute(null);
        Assert.Same(before, vm.Project);
        Assert.True(vm.IsError);
        Assert.Contains("mayor que cero", vm.Status);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
