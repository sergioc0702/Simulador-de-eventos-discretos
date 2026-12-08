using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

/// <summary>
/// Digamma, the regularized incomplete gamma and the normal tail ratio against exact values: closed forms
/// (ψ(n + 1) = Hₙ − γ, P(n, x) as an Erlang sum, P(1/2, x) = erf √x) and 60-digit references computed with
/// Python's decimal module (series and continued fractions carried far past double precision).
/// </summary>
public sealed class SpecialFunctionTests
{
    private const double EulerGamma = 0.57721566490153286;

    private static void Close(double expected, double actual, double relative = 1e-13) =>
        Assert.True(Math.Abs(actual - expected) <= relative * Math.Abs(expected),
            $"expected {expected:R}, got {actual:R} (relative error {Math.Abs(actual - expected) / Math.Abs(expected):E2})");

    [Fact]
    public void Digamma_matches_exact_values()
    {
        Close(-EulerGamma, SpecialFunctions.Digamma(1));
        Close(-1.9635100260214235, SpecialFunctions.Digamma(0.5));
        Close(2.3517525890667211, SpecialFunctions.Digamma(11));
        Close(-10.423754940411077, SpecialFunctions.Digamma(0.1));
        Close(6.9072551956488121, SpecialFunctions.Digamma(1000));
        // Near zero ψ(x) = −1/x − γ + O(x).
        Close(-1e8 - EulerGamma, SpecialFunctions.Digamma(1e-8), 1e-15);
    }

    [Theory]
    [InlineData(0.3)]
    [InlineData(2.7)]
    [InlineData(9.99)]
    [InlineData(50)]
    public void Digamma_follows_its_recurrence(double x) =>
        Close(SpecialFunctions.Digamma(x) + 1 / x, SpecialFunctions.Digamma(x + 1));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Digamma_rejects_values_outside_its_domain(double x) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => SpecialFunctions.Digamma(x));

    [Theory]
    [InlineData(0.001)]
    [InlineData(0.5)]
    [InlineData(3)]
    [InlineData(20)]
    public void Incomplete_gamma_of_shape_one_is_the_exponential(double x)
    {
        Close(-SpecialFunctions.ExpM1(-x), SpecialFunctions.RegularizedGammaP(1, x));
        Close(Math.Exp(-x), SpecialFunctions.RegularizedGammaQ(1, x));
    }

    [Fact]
    public void Incomplete_gamma_matches_exact_values()
    {
        Close(0.32332358381693654, SpecialFunctions.RegularizedGammaP(3, 2)); // 1 − 5e⁻²
        Close(0.95449973610364159, SpecialFunctions.RegularizedGammaP(0.5, 2)); // erf √2
        Close(0.11246291601828489, SpecialFunctions.RegularizedGammaP(0.5, 0.01)); // erf 0,1
        Close(0.51329879827914866, SpecialFunctions.RegularizedGammaP(100, 100), 1e-12);
        Close(0.72544495330960461, SpecialFunctions.RegularizedGammaQ(5, 3.5)); // Poisson(3,5) ≤ 4
        Close(7.1217508628155771e-6, SpecialFunctions.RegularizedGammaQ(10, 30), 1e-12);
    }

    [Fact]
    public void Incomplete_gamma_halves_add_up_to_one()
    {
        foreach (var a in new[] { 0.1, 1, 2.5, 10, 150 })
            foreach (var x in new[] { 0, 0.01, 1, 5, 50, 300 })
                Assert.Equal(1, SpecialFunctions.RegularizedGammaP(a, x) + SpecialFunctions.RegularizedGammaQ(a, x), 14);
        Assert.Equal(0, SpecialFunctions.RegularizedGammaP(2, 0));
        Assert.Equal(1, SpecialFunctions.RegularizedGammaQ(2, 0));
        Assert.Equal(1, SpecialFunctions.RegularizedGammaP(2, double.PositiveInfinity));
        Assert.Equal(0, SpecialFunctions.RegularizedGammaQ(2, double.PositiveInfinity));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    [InlineData(1, -0.5)]
    [InlineData(double.NaN, 1)]
    [InlineData(1, double.NaN)]
    public void Incomplete_gamma_rejects_values_outside_its_domain(double a, double x)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SpecialFunctions.RegularizedGammaP(a, x));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpecialFunctions.RegularizedGammaQ(a, x));
    }

    [Fact]
    public void Normal_tail_ratio_matches_exact_values()
    {
        Close(1.2533141373155003, SpecialFunctions.NormalTailRatio(0)); // √(π/2)
        Close(0.30459029871010330, SpecialFunctions.NormalTailRatio(3));
        Close(0.024984404205720571, SpecialFunctions.NormalTailRatio(40));
        Close(9.99999999999e-7, SpecialFunctions.NormalTailRatio(1e6), 1e-12);
        Assert.Equal(0, SpecialFunctions.NormalTailRatio(double.PositiveInfinity));
        // The two methods meet at 5 without a jump.
        Close(SpecialFunctions.NormalTailRatio(5 - 1e-9), SpecialFunctions.NormalTailRatio(5 + 1e-9), 1e-9);
        Assert.Throws<ArgumentOutOfRangeException>(() => SpecialFunctions.NormalTailRatio(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpecialFunctions.NormalTailRatio(double.NaN));
    }
}
