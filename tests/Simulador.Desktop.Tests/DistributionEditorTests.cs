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
        new EmpiricalDistribution(new EmpiricalPoint(2, 1), new EmpiricalPoint(5, 3)),
        new ExponentialDistribution(1.25) { Location = 0.5 },
        new EmpiricalDistribution(new EmpiricalPoint(2, 1), new EmpiricalPoint(5, 3)) { Interpolation = EmpiricalInterpolation.ToNext },
        new EmpiricalDistribution(new EmpiricalPoint(2, 1), new EmpiricalPoint(5, 3)) { Interpolation = EmpiricalInterpolation.FromPrevious }
    ];

    public static TheoryData<DistributionFamily> Families() => new(Enum.GetValues<DistributionFamily>());

    private static DistributionEditorViewModel Editor(DistributionType type)
    {
        var editor = new DistributionEditorViewModel();
        editor.Type = editor.TypeOptions.Single(option => option.Value == type);
        return editor;
    }

    private static DistributionType TypeOf(DistributionFamily family) => Enum.Parse<DistributionType>(family.ToString());

    [Theory]
    [MemberData(nameof(Families))]
    public void Every_family_is_offered_with_its_catalog_label_and_round_trips(DistributionFamily family)
    {
        var info = DistributionFamilies.Info(family);
        var editor = new DistributionEditorViewModel();
        Assert.Equal(info.Label, editor.TypeOptions.Single(option => option.Value == TypeOf(family)).Label);
        var distribution = new ParametricDistribution(family, DistributionFamilies.Example(family));
        editor.Load(distribution);
        Assert.Equal(TypeOf(family), editor.Type.Value);
        Assert.Equal(distribution, editor.Build("Tiempo"));
        Assert.Equal(info.Hint, editor.Hint);
        var shown = new[] { editor.ShowFirst, editor.ShowSecond, editor.ShowThird, editor.ShowFourth };
        var labels = new[] { editor.FirstLabel, editor.SecondLabel, editor.ThirdLabel, editor.FourthLabel };
        for (var i = 0; i < 4; i++)
        {
            Assert.Equal(i < info.Parameters.Length, shown[i]);
            Assert.Equal(i < info.Parameters.Length ? info.Parameters[i].Label : "", labels[i]);
        }
        Assert.False(editor.ShowPoints);
    }

    [Theory]
    [MemberData(nameof(Families))]
    public void Choosing_a_family_suggests_valid_parameters_with_the_same_average(DistributionFamily family)
    {
        var editor = new DistributionEditorViewModel();
        editor.Load(new ConstantDistribution(4));
        editor.Type = editor.TypeOptions.Single(option => option.Value == TypeOf(family));
        var built = Assert.IsType<ParametricDistribution>(editor.Build("Tiempo"));
        Assert.Equal(family, built.Family);
        if (family == DistributionFamily.Cauchy)
            Assert.Equal(4, built.Parameters[0]);
        else
            Assert.InRange(DistributionFamilies.Moments(family, built.AsSpan()).Mean, 3.8, 4.2);
    }

    [Fact]
    public void A_family_reports_its_mean_spread_and_redrawn_share()
    {
        var gamma = new DistributionEditorViewModel();
        gamma.Load(new ParametricDistribution(DistributionFamily.Gamma, 0, 2, 3));
        Assert.Contains("Media 6 s", gamma.Summary);
        Assert.Contains("desviación 3,464 s", gamma.Summary);
        gamma.Second = "4";
        Assert.Contains("Media 12 s", gamma.Summary);
        gamma.Second = "0";
        Assert.Contains("la escala debe ser un número finito mayor que cero", gamma.Summary);
        gamma.Second = "x";
        Assert.Equal("", gamma.Summary);

        var logistic = new DistributionEditorViewModel();
        logistic.Load(new ParametricDistribution(DistributionFamily.Logistic, 1, 1));
        Assert.Contains("26,89 %", logistic.Summary);

        var heavy = new DistributionEditorViewModel();
        heavy.Load(new ParametricDistribution(DistributionFamily.LogLogistic, 0, 2, 1));
        Assert.Contains("infinita", heavy.Summary);

        var cauchy = new DistributionEditorViewModel();
        cauchy.Load(new ParametricDistribution(DistributionFamily.Cauchy, 10, 1));
        Assert.Contains("no existe", cauchy.Summary);

        Assert.Equal("", Editor(DistributionType.Uniform).Summary);
    }

    [Theory]
    [InlineData(DistributionType.Gamma, "0", "0", "2", "", "la escala debe ser un número finito mayor que cero")]
    [InlineData(DistributionType.Gamma, "-1", "1", "2", "", "la ubicación no puede ser menor que cero")]
    [InlineData(DistributionType.Gamma, "0", "abc", "2", "", "Escala (s)")]
    [InlineData(DistributionType.Logistic, "-5", "1", "", "", "mediana")]
    [InlineData(DistributionType.Erlang, "0", "1", "2,5", "", "entero")]
    [InlineData(DistributionType.Beta, "5", "1", "2", "2", "máximo debe ser mayor que el mínimo")]
    [InlineData(DistributionType.Binomial, "10", "120", "", "", "entre 0 y 100 %")]
    public void Invalid_family_parameters_explain_the_problem_in_spanish(DistributionType type, string first, string second,
        string third, string fourth, string expected)
    {
        var editor = Editor(type);
        (editor.First, editor.Second, editor.Third, editor.Fourth) = (first, second, third, fourth);
        var error = Assert.Throws<ArgumentException>(() => editor.Build("Tiempo de proceso"));
        Assert.Contains(expected, error.Message);
        Assert.StartsWith("Tiempo de proceso", error.Message);
    }

    [Theory]
    [InlineData(DistributionType.EmpiricalToNext)]
    [InlineData(DistributionType.EmpiricalFromPrevious)]
    public void Continuous_tables_need_values_in_order(DistributionType type)
    {
        var editor = Editor(type);
        editor.Points = "5:1; 2:1";
        Assert.Contains("de menor a mayor", Assert.Throws<ArgumentException>(() => editor.Build("Tiempo")).Message);
        editor.Points = "2:1; 5:1";
        var built = Assert.IsType<EmpiricalDistribution>(editor.Build("Tiempo"));
        Assert.Equal(type == DistributionType.EmpiricalToNext ? EmpiricalInterpolation.ToNext : EmpiricalInterpolation.FromPrevious,
            built.Interpolation);
        Assert.True(editor.ShowPoints);
        Assert.False(editor.ShowFirst);
    }

    [Fact]
    public void Continuous_tables_suggest_a_stretch_around_the_current_value()
    {
        var editor = new DistributionEditorViewModel();
        editor.Load(new ConstantDistribution(4));
        editor.Type = editor.TypeOptions.Single(option => option.Value == DistributionType.EmpiricalToNext);
        Assert.Equal(new EmpiricalDistribution(new EmpiricalPoint(2, 1), new EmpiricalPoint(6, 0)) { Interpolation = EmpiricalInterpolation.ToNext },
            editor.Build("Tiempo"));
        editor.Type = editor.TypeOptions.Single(option => option.Value == DistributionType.EmpiricalFromPrevious);
        Assert.Equal(new EmpiricalDistribution(new EmpiricalPoint(2, 0), new EmpiricalPoint(6, 1)) { Interpolation = EmpiricalInterpolation.FromPrevious },
            editor.Build("Tiempo"));
    }

    [Fact]
    public void Exponential_location_is_optional_and_never_negative()
    {
        var editor = Editor(DistributionType.Exponential);
        (editor.First, editor.Second) = ("3", "");
        Assert.Equal(new ExponentialDistribution(3), editor.Build("Tiempo"));
        editor.Second = "1,5";
        Assert.Equal(new ExponentialDistribution(3) { Location = 1.5 }, editor.Build("Tiempo"));
        editor.Second = "-1";
        Assert.Contains("mayor o igual a cero", Assert.Throws<ArgumentException>(() => editor.Build("Tiempo")).Message);
    }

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
        Assert.True(editor.ShowSecond);
        Assert.Equal("Ubicación (s)", editor.SecondLabel);
        Assert.Equal("0", editor.Second);
        Assert.False(editor.ShowThird);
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
