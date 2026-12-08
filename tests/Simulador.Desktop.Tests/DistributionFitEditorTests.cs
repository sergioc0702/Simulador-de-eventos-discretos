using System.Globalization;
using Simulador.Application.Analysis;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class DistributionFitEditorTests
{
    private const string Continuous = "Continuas";
    private const string Discrete = "Discretas (solo valores enteros)";

    /// <summary>The 200 quantiles of an exponential with mean 3: data with exactly that shape.</summary>
    private static string ExponentialText() => string.Join("\n", Enumerable.Range(1, 200)
        .Select(i => (-3 * Math.Log(1 - (i - 0.5) / 200)).ToString("R", CultureInfo.InvariantCulture)));

    private static async Task<DistributionFitViewModel> Fitted(string text, DistributionEditorViewModel? editor = null)
    {
        var fit = new DistributionFitViewModel(editor ?? new DistributionEditorViewModel()) { Data = text };
        await fit.FitAsync();
        return fit;
    }

    private static FitRow Row(DistributionFitViewModel fit, FitFamily family) => fit.Rows.Single(row => row.Candidate.Family == family);

    [Fact]
    public async Task Exponential_times_rank_the_exponential_first_and_select_it()
    {
        var fit = await Fitted(ExponentialText());

        Assert.Equal("", fit.Error);
        Assert.False(fit.HasError);
        Assert.False(fit.IsBusy);
        Assert.Equal(FitFamily.Exponential, fit.Rows[0].Candidate.Family);
        Assert.Same(fit.Rows[0], fit.Selected);
        Assert.Equal(FitFamilies.All.Count(family => !FitFamilies.IsDiscrete(family)), fit.Rows.Count);
        Assert.All(fit.Rows, row => Assert.Equal(Continuous, row.Group));
        Assert.Equal("0,0", fit.Rows[0].Delta);
        Assert.StartsWith("200 valores · media 2,9", fit.Summary);
        Assert.True(fit.CanUse);
        Assert.Equal("Usar Exponencial", fit.UseLabel);
        Assert.NotNull(fit.Histogram);
        Assert.Same(fit.Rows[0].Shape, fit.Shape);
    }

    [Fact]
    public async Task Using_a_row_loads_its_rounded_estimate_and_apply_saves_it()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        vm.SelectNode("maquina");
        Assert.False(vm.Inspector.IsDirty);
        var fit = await Fitted(ExponentialText(), vm.Inspector.Service);
        var rounded = Assert.IsType<ExponentialDistribution>(fit.Selected!.Candidate.ForUse);
        Assert.Equal(double.Parse(rounded.Mean.ToString("G6", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture), rounded.Mean);

        Assert.True(fit.Use());

        Assert.Equal(DistributionType.Exponential, vm.Inspector.Service.Type.Value);
        Assert.Equal(rounded.Mean.ToString("R", CultureInfo.InvariantCulture), vm.Inspector.Service.First);
        Assert.True(vm.Inspector.IsDirty);
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.Inspector.IsDirty);
        var machine = vm.Project.Network.Nodes.OfType<ProcessorNodeDefinition>().Single(node => node.Id == "maquina");
        Assert.Equal(rounded.Mean, Assert.IsType<ExponentialDistribution>(machine.Processor.ProcessingTime).Mean);
    }

    [Fact]
    public async Task Rows_show_parameters_and_figures_in_Spanish()
    {
        var fit = await Fitted("0,5 1 1,5 2 2,5");

        var exponential = Row(fit, FitFamily.Exponential);
        Assert.Equal("Exponencial", exponential.Family);
        Assert.Equal("media 1,5 s", exponential.Parameters);
        Assert.Equal("16,1", exponential.Aic);
        Assert.Matches(@"^\d+,\d$", exponential.Delta);
        Assert.Matches(@"^\d+,\d{3}$", exponential.KolmogorovSmirnov);
        Assert.Matches(@"^\d+,\d{3}$", exponential.AndersonDarling);
        Assert.Contains(exponential.Verdict, new[] { "Sin evidencia en contra", "Rechazada" });
        Assert.Equal("mínimo 0 s · máximo 3 s", Row(fit, FitFamily.Uniform).Parameters);
        Assert.Equal("media 1,5 s · desviación 0,70711 s", Row(fit, FitFamily.Normal).Parameters);
        Assert.Matches(@"^escala \d+,\d+ s · forma \d+(,\d+)?$", Row(fit, FitFamily.Gamma).Parameters);
        Assert.Matches(@"^ubicación \d+,\d+ s · escala \d+,\d+ s$", Row(fit, FitFamily.Logistic).Parameters);
        Assert.DoesNotContain(fit.Rows, row => row.Group == Discrete);
    }

    [Fact]
    public async Task Whole_values_add_the_discrete_families_after_the_continuous_ones()
    {
        var fit = await Fitted("1 2 3 4 5");

        Assert.Equal(Enumerable.Repeat(Continuous, 16).Concat(Enumerable.Repeat(Discrete, 4)), fit.Rows.Select(row => row.Group));
        Assert.Equal("media 3", Row(fit, FitFamily.Poisson).Parameters);
        Assert.Equal("probabilidad de éxito 25 %", Row(fit, FitFamily.Geometric).Parameters);
        Assert.Equal("mínimo 1 · máximo 5", Row(fit, FitFamily.DiscreteUniform).Parameters);
        Assert.Equal("—", Row(fit, FitFamily.Poisson).AndersonDarling);
        var negative = fit.Rows[^1];
        Assert.Equal(FitFamily.NegativeBinomial, negative.Candidate.Family);
        Assert.Equal("No se pudo estimar", negative.Verdict);
        Assert.Equal("", negative.Parameters);
        Assert.Equal("—", negative.Aic);
        Assert.Equal("—", negative.Delta);
        Assert.Equal("—", negative.KolmogorovSmirnov);
        Assert.Equal("La varianza no supera la media: usa Poisson.", negative.Note);
        Assert.False(negative.CanUse);
        Assert.Null(negative.Shape);
        var discrete = fit.Rows.Where(row => row.Group == Discrete && row.Candidate.Exact is not null).ToArray();
        Assert.Contains(discrete, row => row.Delta == "0,0");
    }

    [Fact]
    public async Task A_row_that_cannot_be_used_shows_why_and_leaves_the_editor_alone()
    {
        var editor = new DistributionEditorViewModel();
        editor.First = "7";
        var fit = await Fitted("0 0 0 0 0 0 1 2 3 7", editor);

        var gamma = Row(fit, FitFamily.Gamma);
        Assert.Equal("No aplica", gamma.Verdict);
        Assert.Equal("Hay ceros en los datos y esta familia toma el logaritmo o el inverso de cada valor.", gamma.Note);
        fit.Selected = gamma;
        Assert.False(fit.CanUse);
        Assert.Equal(gamma.Note, fit.SelectedNote);
        Assert.Null(fit.Shape);

        var laplace = Row(fit, FitFamily.Laplace);
        Assert.NotNull(laplace.Candidate.Exact);
        Assert.False(laplace.CanUse);
        fit.Selected = laplace;
        Assert.False(fit.CanUse);
        Assert.Contains("En un tiempo, la mediana (0 s) debe ser mayor que cero", fit.SelectedNote);
        Assert.NotNull(fit.Shape);
        Assert.Equal("Usar Laplace", fit.UseLabel);
        Assert.False(fit.Use());
        Assert.Equal(DistributionType.Constant, editor.Type.Value);
        Assert.Equal("7", editor.First);
    }

    [Fact]
    public async Task Equal_values_suggest_a_constant()
    {
        var editor = new DistributionEditorViewModel();
        var fit = await Fitted("4,5\n4,5\n4,5\n4,5\n4,5", editor);

        Assert.Empty(fit.Rows);
        Assert.Null(fit.Selected);
        Assert.Null(fit.Histogram);
        Assert.Equal("Los 5 valores son iguales a 4,5 s: lo que mejor los describe es una constante.", fit.Summary);
        Assert.True(fit.CanUse);
        Assert.Equal("Usar constante", fit.UseLabel);
        Assert.True(fit.Use());
        Assert.Equal(DistributionType.Constant, editor.Type.Value);
        Assert.Equal("4.5", editor.First);
    }

    [Theory]
    [InlineData("1 2 x 4 5", "«x»")]
    [InlineData("1 2 3", "hay 3")]
    [InlineData("", "hay 0")]
    public async Task Text_that_cannot_be_fitted_shows_why_and_clears_the_results(string text, string expected)
    {
        var fit = await Fitted("1 2 3 4 5");
        fit.Data = text;
        await fit.FitAsync();

        Assert.True(fit.HasError);
        Assert.Contains(expected, fit.Error);
        Assert.Empty(fit.Rows);
        Assert.Null(fit.Selected);
        Assert.Null(fit.Histogram);
        Assert.Null(fit.Shape);
        Assert.Equal("", fit.Summary);
        Assert.False(fit.CanUse);
        Assert.Equal("Usar", fit.UseLabel);
        Assert.False(fit.Use());

        fit.Data = "1 2 3 4 5";
        await fit.FitAsync();
        Assert.False(fit.HasError);
        Assert.Equal("", fit.Error);
        Assert.NotEmpty(fit.Rows);
    }

    [Fact]
    public async Task Fit_command_runs_the_fit()
    {
        var fit = new DistributionFitViewModel(new DistributionEditorViewModel()) { Data = "1 2 3 4 5" };
        Assert.True(fit.FitCommand.CanExecute(null));
        var changed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fit.PropertyChanged += (_, args) => { if (args.PropertyName == nameof(DistributionFitViewModel.Rows)) changed.TrySetResult(); };
        fit.FitCommand.Execute(null);
        await changed.Task.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Equal(20, fit.Rows.Count);
    }

    [Fact]
    public void Editor_must_be_given() =>
        Assert.Throws<ArgumentNullException>(() => new DistributionFitViewModel(null!));

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
