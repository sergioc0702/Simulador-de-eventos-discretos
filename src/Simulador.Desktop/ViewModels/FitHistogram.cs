using System.Windows;
using Simulador.Application.Analysis;

namespace Simulador.Desktop.ViewModels;

/// <summary>What one fitted family expects in the bars of a <see cref="FitHistogram"/>.</summary>
/// <param name="Shares">The probability of each bar, in %.</param>
/// <param name="Curve">For a continuous family, its density times the bar width in % from the first edge to the last,
/// so it reads against the bars; empty for a discrete family, which is drawn as one dot per bar.</param>
public sealed record FitShape(IReadOnlyList<double> Shares, IReadOnlyList<Point> Curve, bool Discrete);

/// <summary>
/// The pasted values as bars of equal width, each with its share of the values in %. Whole values get bars that
/// hold whole numbers, with edges at the halves: one bar per value while there are at most 60, so a discrete
/// family compares value by value. Otherwise the Rice rule gives 2·∛n bars, between 5 and 40.
/// </summary>
public sealed class FitHistogram
{
    private const int MostSingleBars = 60;
    private const int FewestBars = 5;
    private const int MostBars = 40;
    private const int CurveSegments = 240;

    private FitHistogram(double start, double width, double[] shares, bool wholeValues)
    {
        Start = start;
        Width = width;
        Shares = Array.AsReadOnly(shares);
        WholeValues = wholeValues;
    }

    public double Start { get; }
    public double Width { get; }
    public IReadOnlyList<double> Shares { get; }

    /// <summary>Every value is whole: each bar holds the whole numbers between its edges, which fall on halves.</summary>
    public bool WholeValues { get; }

    public int Count => Shares.Count;
    public double End => Edge(Count);
    public double Edge(int bar) => Start + Width * bar;

    public static FitHistogram From(FitData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var values = data.Sorted;
        var minimum = data.Minimum;
        if (data.AllIntegers || data.AllEqual)
        {
            var span = data.Maximum - minimum + 1;
            var width = span <= MostSingleBars ? 1 : Math.Ceiling(span / Bars(values.Count));
            var count = (int)Math.Ceiling(span / width);
            return new FitHistogram(minimum - 0.5, width, SharesOf(values, count, value => (int)((value - minimum) / width)),
                data.AllIntegers);
        }
        var bars = Bars(values.Count);
        var step = (data.Maximum - minimum) / bars;
        return new FitHistogram(minimum, step, SharesOf(values, bars, value => (int)((value - minimum) / step)), false);
    }

    /// <summary>
    /// The family's share of each bar and, if it is continuous, its curve. A discrete family adds the
    /// probabilities of the whole numbers in each bar; a continuous one takes F(right edge) − F(left edge).
    /// </summary>
    public FitShape Model(FitCandidate candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        if (candidate.Exact is null) throw new ArgumentException("The family has no estimate to draw.", nameof(candidate));
        var family = candidate.Family;
        var p = candidate.Parameters.ToArray();
        var shares = new double[Count];
        if (FitFamilies.IsDiscrete(family))
        {
            for (var bar = 0; bar < Count; bar++)
            {
                var sum = 0d;
                for (var k = Math.Max(0, Math.Ceiling(Edge(bar))); k < Edge(bar + 1); k++) sum += FitFamilies.Density(family, p, k);
                shares[bar] = 100 * sum;
            }
            return new FitShape(Array.AsReadOnly(shares), [], true);
        }
        var below = FitFamilies.Cdf(family, p, Start);
        for (var bar = 0; bar < Count; bar++)
        {
            var above = FitFamilies.Cdf(family, p, Edge(bar + 1));
            shares[bar] = 100 * (above - below);
            below = above;
        }
        var curve = new Point[CurveSegments + 1];
        for (var i = 0; i <= CurveSegments; i++)
        {
            var x = i == CurveSegments ? End : Start + (End - Start) * i / CurveSegments;
            curve[i] = new Point(x, FitFamilies.Density(family, p, x) * Width * 100);
        }
        return new FitShape(Array.AsReadOnly(shares), Array.AsReadOnly(curve), false);
    }

    private static int Bars(int count) => Math.Clamp((int)Math.Ceiling(2 * Math.Cbrt(count) - 1e-9), FewestBars, MostBars);

    /// <summary>The share of the values in each of <paramref name="count"/> bars, in %.</summary>
    private static double[] SharesOf(IReadOnlyList<double> values, int count, Func<double, int> bar)
    {
        var counts = new int[count];
        foreach (var value in values) counts[Math.Clamp(bar(value), 0, count - 1)]++;
        return counts.Select(inBar => 100d * inBar / values.Count).ToArray();
    }
}
