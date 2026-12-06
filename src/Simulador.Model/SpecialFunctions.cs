namespace Simulador.Model;

/// <summary>
/// Numerical helpers for the distribution catalog and the samplers. The BCL has no gamma or error
/// function, and its generic LogP1/ExpM1 do not promise accuracy near zero, so these are written out
/// here; the tests compare them with reference values.
/// </summary>
public static class SpecialFunctions
{
    // Lanczos approximation, g = 7, nine coefficients: about 15 significant digits for x ≥ 0.5.
    private static readonly double[] Lanczos =
    [
        0.99999999999980993, 676.5203681218851, -1259.1392167224028, 771.32342877765313, -176.61502916214059,
        12.507343278686905, -0.13857109526572012, 9.9843695780195716e-6, 1.5056327351493116e-7
    ];

    private static readonly double HalfLogTwoPi = 0.5 * Math.Log(2 * Math.PI);

    /// <summary>ln Γ(x) for x &gt; 0.</summary>
    public static double LogGamma(double x)
    {
        if (!(x > 0) || double.IsPositiveInfinity(x))
            throw new ArgumentOutOfRangeException(nameof(x), x, "LogGamma needs a finite x greater than zero.");
        // Reflection: Γ(x)Γ(1 − x) = π / sin(πx), and 1 − x lies in (0.5, 1).
        if (x < 0.5) return Math.Log(Math.PI / Math.Sin(Math.PI * x)) - LogGamma(1 - x);
        x -= 1;
        var sum = Lanczos[0];
        for (var i = 1; i < Lanczos.Length; i++) sum += Lanczos[i] / (x + i);
        var t = x + 7.5;
        return HalfLogTwoPi + (x + 0.5) * Math.Log(t) - t + Math.Log(sum);
    }

    /// <summary>Γ(x) for x &gt; 0.</summary>
    public static double Gamma(double x) => Math.Exp(LogGamma(x));

    /// <summary>Complementary error function: Taylor series below 2, continued fraction above.</summary>
    public static double Erfc(double x)
    {
        if (double.IsNaN(x)) return double.NaN;
        if (x < 0) return 2 - Erfc(-x);
        if (x < 2)
        {
            var term = x;
            var total = x;
            for (var n = 1; n < 200; n++)
            {
                term *= -x * x / n;
                var addition = term / (2 * n + 1);
                total += addition;
                if (Math.Abs(addition) <= 1e-17 * Math.Abs(total)) break;
            }
            return 1 - 2 / Math.Sqrt(Math.PI) * total;
        }
        if (x > 27) return 0;
        // erfc(x) = exp(−x²)/√π · 1/(x + ½/(x + 1/(x + 3⁄2/(x + …)))), evaluated with Lentz's method.
        const double Tiny = 1e-300;
        var f = x;
        var c = x;
        var d = 0d;
        for (var n = 1; n < 500; n++)
        {
            var a = n / 2.0;
            d = x + a * d;
            if (d == 0) d = Tiny;
            c = x + a / c;
            if (c == 0) c = Tiny;
            d = 1 / d;
            var delta = c * d;
            f *= delta;
            if (Math.Abs(delta - 1) < 1e-16) break;
        }
        return Math.Exp(-x * x) / Math.Sqrt(Math.PI) / f;
    }

    /// <summary>Standard normal distribution function Φ(z).</summary>
    public static double NormalCdf(double z) => 0.5 * Erfc(-z / Math.Sqrt(2));

    /// <summary>ln(1 + x) without losing digits when x is close to zero.</summary>
    public static double Log1P(double x)
    {
        var u = 1 + x;
        return u == 1 ? x : Math.Log(u) * x / (u - 1);
    }

    /// <summary>
    /// ψ(x), the derivative of ln Γ(x), for x &gt; 0: the recurrence ψ(x) = ψ(x + 1) − 1/x up to x ≥ 10, then
    /// the asymptotic series ln x − 1/(2x) − Σ B₂ₖ/(2k·x²ᵏ), whose first omitted term is below 1e-16 there.
    /// </summary>
    public static double Digamma(double x)
    {
        if (!(x > 0) || double.IsPositiveInfinity(x))
            throw new ArgumentOutOfRangeException(nameof(x), x, "Digamma needs a finite x greater than zero.");
        var shift = 0d;
        while (x < 10)
        {
            shift -= 1 / x;
            x += 1;
        }
        var f = 1 / (x * x);
        var series = f * (1.0 / 12 - f * (1.0 / 120 - f * (1.0 / 252 - f * (1.0 / 240 - f * (1.0 / 132 - f * (691.0 / 32760 - f / 12))))));
        return shift + Math.Log(x) - 0.5 / x - series;
    }

    /// <summary>P(a, x) = γ(a, x)/Γ(a), the gamma distribution function of shape a at x (scale 1).</summary>
    public static double RegularizedGammaP(double a, double x)
    {
        CheckIncompleteGamma(a, x);
        if (x == 0) return 0;
        if (double.IsPositiveInfinity(x)) return 1;
        return x < a + 1 ? GammaSeries(a, x) : 1 - GammaContinuedFraction(a, x);
    }

    /// <summary>Q(a, x) = 1 − P(a, x), computed directly so the right tail keeps its digits.</summary>
    public static double RegularizedGammaQ(double a, double x)
    {
        CheckIncompleteGamma(a, x);
        if (x == 0) return 1;
        if (double.IsPositiveInfinity(x)) return 0;
        return x < a + 1 ? 1 - GammaSeries(a, x) : GammaContinuedFraction(a, x);
    }

    /// <summary>
    /// Φ(−z)/φ(z) for z ≥ 0 (Mills' ratio), finite where Φ(−z) and φ(z) both underflow: through
    /// <see cref="Erfc"/> below 5 and Laplace's continued fraction 1/(z + 1/(z + 2/(z + 3/(z + …)))) above.
    /// </summary>
    public static double NormalTailRatio(double z)
    {
        if (!(z >= 0)) throw new ArgumentOutOfRangeException(nameof(z), z, "The normal tail ratio needs z ≥ 0.");
        if (double.IsPositiveInfinity(z)) return 0;
        if (z < 5) return 0.5 * Erfc(z / Math.Sqrt(2)) * Math.Sqrt(2 * Math.PI) * Math.Exp(z * z / 2);
        var tail = 0d;
        for (var k = 120; k >= 1; k--) tail = k / (z + tail);
        return 1 / (z + tail);
    }

    private static void CheckIncompleteGamma(double a, double x)
    {
        if (!(a > 0) || double.IsPositiveInfinity(a))
            throw new ArgumentOutOfRangeException(nameof(a), a, "The incomplete gamma needs a finite shape greater than zero.");
        if (!(x >= 0)) throw new ArgumentOutOfRangeException(nameof(x), x, "The incomplete gamma needs x ≥ 0.");
    }

    // e^(−x) xᵃ / Γ(a), the factor both expansions share.
    private static double GammaFactor(double a, double x) => Math.Exp(a * Math.Log(x) - x - LogGamma(a));

    // P(a, x) = e^(−x) xᵃ/Γ(a) · Σ xⁿ/(a(a + 1)…(a + n)); converges fast for x < a + 1.
    private static double GammaSeries(double a, double x)
    {
        var denominator = a;
        var term = 1 / a;
        var sum = term;
        for (var n = 1; n < 1_000_000; n++)
        {
            denominator += 1;
            term *= x / denominator;
            sum += term;
            if (term < sum * 1e-17) break;
        }
        return sum * GammaFactor(a, x);
    }

    // Q(a, x) by the continued fraction of Legendre, evaluated with the modified Lentz method (x ≥ a + 1).
    private static double GammaContinuedFraction(double a, double x)
    {
        const double Tiny = 1e-300;
        var b = x + 1 - a;
        var c = 1 / Tiny;
        var d = 1 / b;
        var h = d;
        for (var i = 1; i < 1_000_000; i++)
        {
            var an = -i * (i - a);
            b += 2;
            d = an * d + b;
            if (Math.Abs(d) < Tiny) d = Tiny;
            c = b + an / c;
            if (Math.Abs(c) < Tiny) c = Tiny;
            d = 1 / d;
            var delta = d * c;
            h *= delta;
            if (Math.Abs(delta - 1) < 3e-16) break;
        }
        return h * GammaFactor(a, x);
    }

    /// <summary>eˣ − 1 without losing digits when x is close to zero.</summary>
    public static double ExpM1(double x)
    {
        var u = Math.Exp(x);
        if (u == 1) return x;
        if (double.IsPositiveInfinity(u)) return u;
        var um1 = u - 1;
        return um1 == -1 ? -1 : um1 * x / Math.Log(u);
    }
}
