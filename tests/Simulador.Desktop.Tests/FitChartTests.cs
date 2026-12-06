using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Simulador.Application.Analysis;
using Simulador.Desktop.Controls;
using Simulador.Desktop.ViewModels;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class FitChartTests
{
    private static FitCandidate Candidate(FitReport report, FitFamily family) =>
        report.Continuous.Concat(report.Discrete).Single(candidate => candidate.Family == family);

    [Fact]
    public void Whole_values_in_a_short_range_get_one_bar_each()
    {
        var histogram = FitHistogram.From(FitData.From([0, 1, 2, 3, 3, 4, 5, 6, 7, 8, 9]));

        Assert.True(histogram.WholeValues);
        Assert.Equal(-0.5, histogram.Start);
        Assert.Equal(1, histogram.Width);
        Assert.Equal(10, histogram.Count);
        Assert.Equal(9.5, histogram.End);
        Assert.Equal(200d / 11, histogram.Shares[3], 12);
        Assert.Equal(100, histogram.Shares.Sum(), 10);
    }

    [Fact]
    public void Whole_values_in_a_wide_range_share_bars_of_whole_width()
    {
        var histogram = FitHistogram.From(FitData.From(Enumerable.Range(0, 200).Select(value => (double)value)));

        Assert.True(histogram.WholeValues);
        Assert.Equal(-0.5, histogram.Start);
        Assert.Equal(17, histogram.Width);
        Assert.Equal(12, histogram.Count);
        Assert.All(histogram.Shares.Take(11), share => Assert.Equal(8.5, share, 12));
        Assert.Equal(6.5, histogram.Shares[11], 12);
    }

    [Theory]
    [InlineData(5, 5)]
    [InlineData(1000, 20)]
    [InlineData(100_000, 40)]
    public void Fractional_values_follow_the_Rice_rule_between_5_and_40_bars(int count, int bars)
    {
        var data = FitData.From(Enumerable.Range(0, count).Select(i => 0.25 + 10.0 * i / count));
        var histogram = FitHistogram.From(data);

        Assert.False(histogram.WholeValues);
        Assert.Equal(bars, histogram.Count);
        Assert.Equal(data.Minimum, histogram.Start);
        Assert.Equal(data.Maximum, histogram.End, 12);
        Assert.Equal(100, histogram.Shares.Sum(), 9);
        Assert.True(histogram.Shares[^1] > 0);
    }

    [Fact]
    public void A_continuous_model_gives_its_share_per_bar_and_a_density_curve()
    {
        var data = FitData.From(Enumerable.Range(1, 60).Select(i => 0.1 + -2 * Math.Log(1 - (i - 0.5) / 60)));
        var histogram = FitHistogram.From(data);
        var candidate = Candidate(DistributionFit.Fit(data), FitFamily.Gamma);
        var p = candidate.Parameters.ToArray();

        var shape = histogram.Model(candidate);

        Assert.False(shape.Discrete);
        Assert.Equal(histogram.Count, shape.Shares.Count);
        for (var bar = 0; bar < histogram.Count; bar++)
        {
            var expected = 100 * (FitFamilies.Cdf(FitFamily.Gamma, p, histogram.Edge(bar + 1)) - FitFamilies.Cdf(FitFamily.Gamma, p, histogram.Edge(bar)));
            Assert.Equal(expected, shape.Shares[bar], 12);
        }
        Assert.True(shape.Curve.Count > 100);
        Assert.Equal(histogram.Start, shape.Curve[0].X, 12);
        Assert.Equal(histogram.End, shape.Curve[^1].X, 12);
        var middle = shape.Curve[shape.Curve.Count / 2];
        Assert.Equal(FitFamilies.Density(FitFamily.Gamma, p, middle.X) * histogram.Width * 100, middle.Y, 12);
    }

    [Fact]
    public void A_discrete_model_gives_the_probability_of_each_bar()
    {
        var data = FitData.From([0, 1, 1, 2, 2, 2, 3, 3, 4, 6]);
        var histogram = FitHistogram.From(data);
        var candidate = Candidate(DistributionFit.Fit(data), FitFamily.Poisson);
        var p = candidate.Parameters.ToArray();

        var shape = histogram.Model(candidate);

        Assert.True(shape.Discrete);
        Assert.Empty(shape.Curve);
        Assert.Equal(7, shape.Shares.Count);
        for (var k = 0; k <= 6; k++) Assert.Equal(100 * FitFamilies.Density(FitFamily.Poisson, p, k), shape.Shares[k], 12);
    }

    [Fact]
    public void A_wide_discrete_bar_adds_the_probabilities_of_its_values()
    {
        var data = FitData.From(Enumerable.Range(0, 200).Select(value => (double)(value % 2 == 0 ? value : value / 2)));
        var histogram = FitHistogram.From(data);
        var candidate = Candidate(DistributionFit.Fit(data), FitFamily.Geometric);
        var p = candidate.Parameters.ToArray();

        var shape = histogram.Model(candidate);

        var first = Enumerable.Range(0, (int)histogram.Width).Sum(k => FitFamilies.Density(FitFamily.Geometric, p, k));
        Assert.Equal(100 * first, shape.Shares[0], 10);
    }

    [Fact]
    public async Task Chart_draws_bars_curves_dots_and_the_empty_state()
    {
        var continuous = FitData.From(Enumerable.Range(1, 60).Select(i => 0.1 + -2 * Math.Log(1 - (i - 0.5) / 60)));
        var counts = FitData.From([0, 1, 1, 2, 2, 2, 3, 3, 4, 6]);
        var curveHistogram = FitHistogram.From(continuous);
        var curve = curveHistogram.Model(Candidate(DistributionFit.Fit(continuous), FitFamily.Gamma));
        var dotsHistogram = FitHistogram.From(counts);
        var dots = dotsHistogram.Model(Candidate(DistributionFit.Fit(counts), FitFamily.Poisson));
        var spike = curveHistogram.Model(Candidate(DistributionFit.Fit(continuous), FitFamily.Weibull)) with
        {
            Curve = [new Point(curveHistogram.Start, double.PositiveInfinity), new Point(curveHistogram.End, double.NaN)]
        };

        await OnStaThread(() =>
        {
            Assert.True(Draws(new FitChart { Histogram = curveHistogram, Shape = curve, ModelLabel = "Gamma" }));
            Assert.True(Draws(new FitChart { Histogram = dotsHistogram, Shape = dots, ModelLabel = "Poisson" }));
            Assert.True(Draws(new FitChart { Histogram = curveHistogram, Shape = spike, ModelLabel = "Weibull" }));
            Assert.True(Draws(new FitChart { Histogram = curveHistogram }));
            Assert.True(Draws(new FitChart()));
            var hover = new FitChart { Histogram = dotsHistogram, Shape = dots, ModelLabel = "Poisson" };
            Draws(hover);
            Assert.Null(hover.HoverText);
            hover.Highlight(2);
            Assert.Equal("2 s: 30 % de los datos · modelo 26,1 %", hover.HoverText);
            hover.Highlight(null);
            Assert.Null(hover.HoverText);
        });
    }

    private static bool Draws(FitChart chart)
    {
        chart.Measure(new Size(640, 260));
        chart.Arrange(new Rect(0, 0, 640, 260));
        var bitmap = new RenderTargetBitmap(640, 260, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(chart);
        var pixels = new byte[640 * 260 * 4];
        bitmap.CopyPixels(pixels, 640 * 4, 0);
        return pixels.Any(value => value != 255);
    }

    private static async Task OnStaThread(Action action)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try { action(); completion.SetResult(); }
            catch (Exception error) { completion.SetException(error); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        await completion.Task;
    }
}
