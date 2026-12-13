using System.Collections.Immutable;
using System.Globalization;

namespace Simulador.Model;

/// <summary>
/// The parametric families beyond the original six kinds. Parameter order and meaning follow FlexSim and
/// ExpertFit (location, scale, shape), so a fitted distribution can be written as published. Each family
/// documents its formula in <see cref="DistributionFamilies"/> and in docs/EDITOR.md.
/// </summary>
public enum DistributionFamily
{
    Gamma, Erlang, Weibull, Lognormal, Lognormal2, LognormalMeanStdDev, LogLogistic, LogLaplace, InverseGaussian,
    PearsonT5, PearsonT6, InvertedWeibull, Pareto, JohnsonBounded, JohnsonUnbounded, Beta,
    Logistic, Laplace, Cauchy, ExtremeValueMax, ExtremeValueMin,
    Poisson, Binomial, Bernoulli, Geometric, NegativeBinomial, Hypergeometric, Logarithmic, DiscreteUniform
}

public enum ParameterKind { Real, Positive, Count, CountOrZero, Integer, Percent, PositivePercent, OpenFraction }

/// <param name="Name">Name in project files.</param>
/// <param name="Label">Field label in the editor.</param>
/// <param name="Noun">The parameter inside a sentence, with its article («la escala»).</param>
/// <param name="TimeFloor">In a time it cannot be negative: a location, a lower bound or a returned value.</param>
public sealed record FamilyParameter(string Name, string Label, string Noun, ParameterKind Kind, bool TimeFloor = false, bool IsDuration = false);

/// <param name="Literal">Type name in project files.</param>
/// <param name="Function">Function name in expressions.</param>
/// <param name="CanBeNegative">Unbounded below: a time draws again until the value is not negative.</param>
public sealed record FamilyInfo(DistributionFamily Family, string Literal, string Function, string Label, string Hint,
    ImmutableArray<FamilyParameter> Parameters, bool CanBeNegative, bool IsDiscrete);

/// <summary>
/// Catalog of the families: names, parameters, validity rules in Spanish, moments, medians and the share
/// of negative draws. Formulas, with γ the location, β the scale and α the shape:
/// gamma γ + β·G(α); Erlang the same with an integer shape; Weibull γ + β(−ln U)^(1/α);
/// lognormal γ + e^(μ + σZ); lognormal2 γ + β·e^(σZ); log-logistic γ + β(U/(1 − U))^(1/α);
/// log-Laplace γ + β·e^L with L Laplace of scale 1/α; inverse Gaussian of mean β and shape α, plus γ;
/// Pearson V γ + β/G(α); Pearson VI γ + β·G(α₁)/G(α₂); inverted Weibull γ + β(−ln U)^(−1/α);
/// Pareto c·U^(−1/α); Johnson SB a + (b − a)/(1 + e^(−(Z − α₁)/α₂)); Johnson SU γ + β·sinh((Z − α₁)/α₂);
/// beta a + (b − a)·G₁/(G₁ + G₂); logistic, Laplace, Cauchy and Gumbel by inversion.
/// Discrete: Poisson, binomial, geometric and negative binomial count failures as in Law &amp; Kelton;
/// probabilities are percentages, as in FlexSim's bernoulli and binomial.
/// </summary>
public static class DistributionFamilies
{
    /// <summary>The log-scale shape that FlexSim's lognormalmeanstdev fixes.</summary>
    public const double MeanStdDevShape = 0.75;

    /// <summary>Largest count or mean of a discrete family, so draws stay exact integers and quick.</summary>
    public const double LargestCount = int.MaxValue;

    private const double Euler = 0.57721566490153286;
    private const double LogLogTwo = -0.36651292058166435;
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");

    private static readonly FamilyParameter Location = new FamilyParameter("location", "Ubicación (s)", "la ubicación", ParameterKind.Real, true, IsDuration: true);
    private static readonly FamilyParameter Center = new FamilyParameter("location", "Ubicación (s)", "la ubicación", ParameterKind.Real, IsDuration: true);
    private static readonly FamilyParameter Scale = new FamilyParameter("scale", "Escala (s)", "la escala", ParameterKind.Positive, IsDuration: true);
    private static readonly FamilyParameter Shape = new FamilyParameter("shape", "Forma", "la forma", ParameterKind.Positive);
    private static readonly FamilyParameter WholeShape = new FamilyParameter("shape", "Forma (entero)", "la forma", ParameterKind.Count);
    private static readonly FamilyParameter Shape1 = new FamilyParameter("shape1", "Forma 1", "la forma 1", ParameterKind.Positive);
    private static readonly FamilyParameter Shape2 = new FamilyParameter("shape2", "Forma 2", "la forma 2", ParameterKind.Positive);
    private static readonly FamilyParameter FreeShape1 = new FamilyParameter("shape1", "Forma 1", "la forma 1", ParameterKind.Real);
    private static readonly FamilyParameter Minimum = new FamilyParameter("min", "Mínimo (s)", "el mínimo", ParameterKind.Real, true, IsDuration: true);
    private static readonly FamilyParameter Maximum = new FamilyParameter("max", "Máximo (s)", "el máximo", ParameterKind.Real, IsDuration: true);
    private static readonly FamilyParameter Probability =
        new FamilyParameter("probability", "Probabilidad de éxito (%)", "la probabilidad de éxito", ParameterKind.Percent);
    private static readonly FamilyParameter SomeProbability =
        new FamilyParameter("probability", "Probabilidad de éxito (%)", "la probabilidad de éxito", ParameterKind.PositivePercent);

    private static readonly FamilyInfo[] Infos =
    [
        Family(DistributionFamily.Gamma, "gamma", "gamma", "Gamma",
            "Tiempos de tareas con cola a la derecha. Media = ubicación + forma × escala.", false, false, Location, Scale, Shape),
        Family(DistributionFamily.Erlang, "erlang", "erlang", "Erlang",
            "Suma de tantas etapas exponenciales como indique la forma. Media = ubicación + forma × escala.", false, false,
            Location, Scale, WholeShape),
        Family(DistributionFamily.Weibull, "weibull", "weibull", "Weibull",
            "Tiempos entre fallas o de tareas manuales. Con forma 1 es la exponencial.", false, false, Location, Scale, Shape),
        Family(DistributionFamily.Lognormal, "lognormal", "lognormal", "Lognormal (parámetros del logaritmo)",
            "Da la media y la desviación del logaritmo de (tiempo − ubicación).", false, false, Location,
            new FamilyParameter("logMean", "Media del logaritmo", "la media del logaritmo", ParameterKind.Real),
            new FamilyParameter("logStdDev", "Desviación del logaritmo", "la desviación del logaritmo", ParameterKind.Positive)),
        Family(DistributionFamily.Lognormal2, "lognormal2", "lognormal2", "Lognormal (escala y forma)",
            "Como en ExpertFit: la escala es la mediana sobre la ubicación y la forma es la desviación del logaritmo.",
            false, false, Location, Scale, Shape),
        Family(DistributionFamily.LognormalMeanStdDev, "lognormalMeanStdDev", "lognormalmd", "Lognormal (media y desviación)",
            "Sin datos: da exactamente esa media y desviación, con forma 0,75 y cola a la derecha.", false, false,
            new FamilyParameter("mean", "Media (s)", "la media", ParameterKind.Positive, IsDuration: true),
            new FamilyParameter("stdDev", "Desviación estándar (s)", "la desviación", ParameterKind.Positive, IsDuration: true)),
        Family(DistributionFamily.LogLogistic, "logLogistic", "loglogistica", "Log-logística",
            "Tiempos de tareas. Con forma 1 o menor la media es infinita.", false, false, Location, Scale, Shape),
        Family(DistributionFamily.LogLaplace, "logLaplace", "loglaplace", "Log-Laplace",
            "La escala es la mediana sobre la ubicación. Con forma 1 o menor la media es infinita.", false, false,
            Location, Scale, Shape),
        Family(DistributionFamily.InverseGaussian, "inverseGaussian", "gaussianainversa", "Gaussiana inversa",
            "La escala es la media sobre la ubicación; una forma mayor da menos dispersión.", false, false, Location, Scale, Shape),
        Family(DistributionFamily.PearsonT5, "pearsonT5", "pearson5", "Pearson tipo V",
            "La escala dividida entre una gamma: cola larga a la derecha.", false, false, Location, Scale, Shape),
        Family(DistributionFamily.PearsonT6, "pearsonT6", "pearson6", "Pearson tipo VI",
            "La escala por el cociente de dos gammas: cola larga a la derecha.", false, false, Location, Scale, Shape1, Shape2),
        Family(DistributionFamily.InvertedWeibull, "invertedWeibull", "weibullinversa", "Weibull invertida",
            "La inversa de una Weibull: cola larga a la derecha.", false, false, Location, Scale, Shape),
        Family(DistributionFamily.Pareto, "pareto", "pareto", "Pareto",
            "Desde el mínimo, con cola muy larga. Con forma 1 o menor la media es infinita.", false, false,
            new FamilyParameter("min", "Mínimo (s)", "el mínimo", ParameterKind.Positive, IsDuration: true), Shape),
        Family(DistributionFamily.JohnsonBounded, "johnsonBounded", "johnsonsb", "Johnson SB (acotada)",
            "Entre el mínimo y el máximo, con formas muy variadas.", false, false, Minimum, Maximum, FreeShape1, Shape2),
        Family(DistributionFamily.JohnsonUnbounded, "johnsonUnbounded", "johnsonsu", "Johnson SU (sin límites)",
            "Sin límites y con formas muy variadas. En un tiempo, los negativos se vuelven a sortear.", true, false,
            Center, Scale, FreeShape1, Shape2),
        Family(DistributionFamily.Beta, "beta", "beta", "Beta",
            "Entre el mínimo y el máximo. Formas 1 y 1 dan la uniforme.", false, false, Minimum, Maximum, Shape1, Shape2),
        Family(DistributionFamily.Logistic, "logistic", "logistica", "Logística",
            "Simétrica, como la normal pero con colas más pesadas. En un tiempo, los negativos se vuelven a sortear.",
            true, false, Center, Scale),
        Family(DistributionFamily.Laplace, "laplace", "laplace", "Laplace",
            "Simétrica, con pico en la ubicación. En un tiempo, los negativos se vuelven a sortear.", true, false, Center, Scale),
        Family(DistributionFamily.Cauchy, "cauchy", "cauchy", "Cauchy",
            "Colas tan pesadas que la media no existe. En un tiempo, los negativos se vuelven a sortear.", true, false, Center, Scale),
        Family(DistributionFamily.ExtremeValueMax, "extremeValueMax", "gumbelmax", "Valor extremo de máximos (Gumbel)",
            "El mayor de muchos valores: cola a la derecha. En un tiempo, los negativos se vuelven a sortear.", true, false,
            Center, Scale),
        Family(DistributionFamily.ExtremeValueMin, "extremeValueMin", "gumbelmin", "Valor extremo de mínimos",
            "El menor de muchos valores: cola a la izquierda. En un tiempo, los negativos se vuelven a sortear.", true, false,
            Center, Scale),
        Family(DistributionFamily.Poisson, "poisson", "poisson", "Poisson",
            "Cantidades enteras con esa media, por ejemplo llegadas en un intervalo.", false, true,
            new FamilyParameter("mean", "Media", "la media", ParameterKind.Positive)),
        Family(DistributionFamily.Binomial, "binomial", "binomial", "Binomial",
            "Éxitos en un número de ensayos; la probabilidad va en %.", false, true,
            new FamilyParameter("trials", "Ensayos", "el número de ensayos", ParameterKind.Count), Probability),
        Family(DistributionFamily.Bernoulli, "bernoulli", "bernoulli", "Bernoulli (dos valores)",
            "El valor de éxito con esa probabilidad (%) y, si no, el otro.", false, true, Probability,
            new FamilyParameter("success", "Valor si hay éxito (s)", "el valor si hay éxito", ParameterKind.Real, true, IsDuration: true),
            new FamilyParameter("failure", "Valor si no hay éxito (s)", "el valor si no hay éxito", ParameterKind.Real, true, IsDuration: true)),
        Family(DistributionFamily.Geometric, "geometric", "geometrica", "Geométrica",
            "Fracasos antes del primer éxito; la probabilidad va en %.", false, true, SomeProbability),
        Family(DistributionFamily.NegativeBinomial, "negativeBinomial", "binomialneg", "Binomial negativa",
            "Fracasos antes de lograr los éxitos buscados; la probabilidad va en %.", false, true,
            new FamilyParameter("successes", "Éxitos buscados", "el número de éxitos", ParameterKind.Count), SomeProbability),
        Family(DistributionFamily.Hypergeometric, "hypergeometric", "hipergeometrica", "Hipergeométrica",
            "Éxitos al sacar sin reponer de una población que tiene esa cantidad de éxitos.", false, true,
            new FamilyParameter("draws", "Extracciones", "las extracciones", ParameterKind.CountOrZero),
            new FamilyParameter("successes", "Éxitos en la población", "los éxitos de la población", ParameterKind.CountOrZero),
            new FamilyParameter("population", "Población", "la población", ParameterKind.Count)),
        Family(DistributionFamily.Logarithmic, "logarithmic", "logaritmica", "Logarítmica",
            "Enteros desde 1, cada vez menos probables; θ va entre 0 y 1.", false, true,
            new FamilyParameter("theta", "θ (entre 0 y 1)", "θ", ParameterKind.OpenFraction)),
        Family(DistributionFamily.DiscreteUniform, "discreteUniform", "uniformedisc", "Uniforme discreta",
            "Cualquier entero entre el mínimo y el máximo, con igual probabilidad.", false, true,
            new FamilyParameter("min", "Mínimo (entero)", "el mínimo", ParameterKind.Integer, true),
            new FamilyParameter("max", "Máximo (entero)", "el máximo", ParameterKind.Integer))
    ];

    private static readonly Dictionary<string, DistributionFamily> Literals =
        Infos.ToDictionary(info => info.Literal, info => info.Family, StringComparer.Ordinal);

    private static readonly Dictionary<string, DistributionFamily> Functions =
        Infos.ToDictionary(info => info.Function, info => info.Family, StringComparer.OrdinalIgnoreCase);

    /// <summary>Every family, in the order the editor offers them.</summary>
    public static IReadOnlyList<FamilyInfo> All { get; } = Array.AsReadOnly(Infos);

    public static FamilyInfo Info(DistributionFamily family) =>
        Enum.IsDefined(family) ? Infos[(int)family] : throw new ArgumentOutOfRangeException(nameof(family), family, "Unknown family.");

    public static bool TryFromLiteral(string literal, out DistributionFamily family) => Literals.TryGetValue(literal, out family);

    public static bool TryFromFunction(string function, out DistributionFamily family) => Functions.TryGetValue(function, out family);

    /// <summary>Valid parameters that keep a time at a few seconds, for examples and tests.</summary>
    public static double[] Example(DistributionFamily family) => family switch
    {
        DistributionFamily.Gamma or DistributionFamily.Erlang => [0, 2, 3],
        DistributionFamily.Weibull => [0, 3, 1.5],
        DistributionFamily.Lognormal => [0, 1, 0.5],
        DistributionFamily.Lognormal2 => [0, 3, 0.5],
        DistributionFamily.LognormalMeanStdDev => [10, 3],
        DistributionFamily.LogLogistic or DistributionFamily.LogLaplace => [0, 5, 4],
        DistributionFamily.InverseGaussian => [0, 5, 20],
        DistributionFamily.PearsonT5 => [0, 8, 5],
        DistributionFamily.PearsonT6 => [0, 5, 3, 6],
        DistributionFamily.InvertedWeibull => [0, 4, 4],
        DistributionFamily.Pareto => [2, 3],
        DistributionFamily.JohnsonBounded => [1, 9, 0, 1],
        DistributionFamily.JohnsonUnbounded => [10, 2, 0, 2],
        DistributionFamily.Beta => [1, 9, 2, 3],
        DistributionFamily.Logistic or DistributionFamily.Laplace or DistributionFamily.Cauchy => [10, 1],
        DistributionFamily.ExtremeValueMax or DistributionFamily.ExtremeValueMin => [10, 2],
        DistributionFamily.Poisson => [4],
        DistributionFamily.Binomial => [10, 30],
        DistributionFamily.Bernoulli => [30, 5, 2],
        DistributionFamily.Geometric => [25],
        DistributionFamily.NegativeBinomial => [3, 40],
        DistributionFamily.Hypergeometric => [10, 30, 100],
        DistributionFamily.Logarithmic => [0.5],
        DistributionFamily.DiscreteUniform => [1, 6],
        _ => throw new ArgumentOutOfRangeException(nameof(family), family, "Unknown family.")
    };

    /// <summary>
    /// What is wrong with these parameters, in Spanish and without a leading capital, or null. Times also
    /// need values that cannot be negative and, for families unbounded below, a positive median: then at
    /// least half of the draws are accepted and redrawing negatives always ends.
    /// </summary>
    public static string? Problem(DistributionFamily family, ReadOnlySpan<double> p, bool forTimes)
    {
        var info = Info(family);
        if (p.Length != info.Parameters.Length) return $"lleva {info.Parameters.Length} parámetros.";
        for (var i = 0; i < p.Length; i++)
        {
            var parameter = info.Parameters[i];
            if (KindProblem(parameter, p[i]) is { } problem) return problem;
            if (forTimes && parameter.TimeFloor && p[i] < 0) return $"en un tiempo, {parameter.Noun} no puede ser menor que cero.";
        }
        switch (family)
        {
            case DistributionFamily.Beta or DistributionFamily.JohnsonBounded when p[1] <= p[0]:
                return "el máximo debe ser mayor que el mínimo.";
            case DistributionFamily.DiscreteUniform when p[1] < p[0]:
                return "el máximo no puede ser menor que el mínimo.";
            case DistributionFamily.Hypergeometric when p[0] > p[2] || p[1] > p[2]:
                return "las extracciones y los éxitos de la población no pueden superar la población.";
        }
        // Counts without an upper bound: a larger mean would need draws beyond exact integers.
        if (family is DistributionFamily.Poisson or DistributionFamily.Geometric or DistributionFamily.NegativeBinomial
                or DistributionFamily.Logarithmic && Moments(family, p).Mean > LargestCount)
            return $"el valor medio no puede pasar de {LargestCount:0}.";
        if (!forTimes) return null;
        if (family == DistributionFamily.LognormalMeanStdDev)
        {
            var largest = p[0] * Math.Sqrt(SpecialFunctions.ExpM1(MeanStdDevShape * MeanStdDevShape));
            if (p[1] > largest)
                return $"en un tiempo, la desviación no puede pasar de {Number(largest)} s con esa media: la ubicación quedaría negativa.";
        }
        if (info.CanBeNegative && !(Median(family, p) > 0))
            return $"en un tiempo, la mediana ({Number(Median(family, p))} s) debe ser mayor que cero: sube la ubicación.";
        return null;
    }

    /// <summary>Mean and variance; +∞ when infinite and NaN when undefined (Cauchy).</summary>
    public static (double Mean, double Variance) Moments(DistributionFamily family, ReadOnlySpan<double> p)
    {
        switch (family)
        {
            case DistributionFamily.Gamma or DistributionFamily.Erlang:
                return (p[0] + p[2] * p[1], p[2] * p[1] * p[1]);
            case DistributionFamily.Weibull:
            {
                var g1 = SpecialFunctions.Gamma(1 + 1 / p[2]);
                return (p[0] + p[1] * g1, p[1] * p[1] * (SpecialFunctions.Gamma(1 + 2 / p[2]) - g1 * g1));
            }
            case DistributionFamily.Lognormal:
                return LognormalMoments(p[0], Math.Exp(p[1]), p[2]);
            case DistributionFamily.Lognormal2:
                return LognormalMoments(p[0], p[1], p[2]);
            case DistributionFamily.LognormalMeanStdDev:
                return (p[0], p[1] * p[1]);
            case DistributionFamily.LogLogistic:
            {
                var theta = Math.PI / p[2];
                var mean = p[2] > 1 ? p[0] + p[1] * theta / Math.Sin(theta) : double.PositiveInfinity;
                var sine = Math.Sin(theta);
                var variance = p[2] > 2
                    ? p[1] * p[1] * (2 * theta / Math.Sin(2 * theta) - theta * theta / (sine * sine))
                    : double.PositiveInfinity;
                return (mean, variance);
            }
            case DistributionFamily.LogLaplace:
            {
                var a2 = p[2] * p[2];
                return (p[2] > 1 ? p[0] + p[1] * a2 / (a2 - 1) : double.PositiveInfinity,
                    p[2] > 2 ? p[1] * p[1] * a2 * (2 * a2 + 1) / ((a2 - 1) * (a2 - 1) * (a2 - 4)) : double.PositiveInfinity);
            }
            case DistributionFamily.InverseGaussian:
                return (p[0] + p[1], p[1] * p[1] * p[1] / p[2]);
            case DistributionFamily.PearsonT5:
                return (p[2] > 1 ? p[0] + p[1] / (p[2] - 1) : double.PositiveInfinity,
                    p[2] > 2 ? p[1] * p[1] / ((p[2] - 1) * (p[2] - 1) * (p[2] - 2)) : double.PositiveInfinity);
            case DistributionFamily.PearsonT6:
                return (p[3] > 1 ? p[0] + p[1] * p[2] / (p[3] - 1) : double.PositiveInfinity,
                    p[3] > 2 ? p[1] * p[1] * p[2] * (p[2] + p[3] - 1) / ((p[3] - 2) * (p[3] - 1) * (p[3] - 1)) : double.PositiveInfinity);
            case DistributionFamily.InvertedWeibull:
            {
                if (!(p[2] > 1)) return (double.PositiveInfinity, double.PositiveInfinity);
                var g1 = SpecialFunctions.Gamma(1 - 1 / p[2]);
                return (p[0] + p[1] * g1,
                    p[2] > 2 ? p[1] * p[1] * (SpecialFunctions.Gamma(1 - 2 / p[2]) - g1 * g1) : double.PositiveInfinity);
            }
            case DistributionFamily.Pareto:
                return (p[1] > 1 ? p[0] * p[1] / (p[1] - 1) : double.PositiveInfinity,
                    p[1] > 2 ? p[0] * p[0] * p[1] / ((p[1] - 1) * (p[1] - 1) * (p[1] - 2)) : double.PositiveInfinity);
            case DistributionFamily.JohnsonBounded:
                return JohnsonBoundedMoments(p[0], p[1], p[2], p[3]);
            case DistributionFamily.JohnsonUnbounded:
            {
                var w = Math.Exp(1 / (p[3] * p[3]));
                return (p[0] - p[1] * Math.Sqrt(w) * Math.Sinh(p[2] / p[3]),
                    p[1] * p[1] / 2 * (w - 1) * (w * Math.Cosh(2 * p[2] / p[3]) + 1));
            }
            case DistributionFamily.Beta:
            {
                var sum = p[2] + p[3];
                var range = p[1] - p[0];
                return (p[0] + range * p[2] / sum, range * range * p[2] * p[3] / (sum * sum * (sum + 1)));
            }
            case DistributionFamily.Logistic:
                return (p[0], p[1] * p[1] * Math.PI * Math.PI / 3);
            case DistributionFamily.Laplace:
                return (p[0], 2 * p[1] * p[1]);
            case DistributionFamily.Cauchy:
                return (double.NaN, double.NaN);
            case DistributionFamily.ExtremeValueMax:
                return (p[0] + p[1] * Euler, Math.PI * Math.PI * p[1] * p[1] / 6);
            case DistributionFamily.ExtremeValueMin:
                return (p[0] - p[1] * Euler, Math.PI * Math.PI * p[1] * p[1] / 6);
            case DistributionFamily.Poisson:
                return (p[0], p[0]);
            case DistributionFamily.Binomial:
            {
                var q = p[1] / 100;
                return (p[0] * q, p[0] * q * (1 - q));
            }
            case DistributionFamily.Bernoulli:
            {
                var q = p[0] / 100;
                return (q * p[1] + (1 - q) * p[2], q * (1 - q) * (p[1] - p[2]) * (p[1] - p[2]));
            }
            case DistributionFamily.Geometric:
            {
                var q = p[0] / 100;
                return ((1 - q) / q, (1 - q) / (q * q));
            }
            case DistributionFamily.NegativeBinomial:
            {
                var q = p[1] / 100;
                return (p[0] * (1 - q) / q, p[0] * (1 - q) / (q * q));
            }
            case DistributionFamily.Hypergeometric:
            {
                var share = p[1] / p[2];
                var variance = p[2] > 1 ? p[0] * share * (1 - share) * (p[2] - p[0]) / (p[2] - 1) : 0;
                return (p[0] * share, variance);
            }
            case DistributionFamily.Logarithmic:
            {
                var a = -1 / SpecialFunctions.Log1P(-p[0]);
                var mean = a * p[0] / (1 - p[0]);
                return (mean, a * p[0] * (1 - a * p[0]) / ((1 - p[0]) * (1 - p[0])));
            }
            case DistributionFamily.DiscreteUniform:
            {
                var count = p[1] - p[0] + 1;
                return ((p[0] + p[1]) / 2, (count * count - 1) / 12);
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family), family, "Unknown family.");
        }
    }

    /// <summary>Median of the families that are unbounded below, where a time needs it above zero.</summary>
    public static double Median(DistributionFamily family, ReadOnlySpan<double> p) => family switch
    {
        DistributionFamily.Logistic or DistributionFamily.Laplace or DistributionFamily.Cauchy => p[0],
        DistributionFamily.ExtremeValueMax => p[0] - p[1] * LogLogTwo,
        DistributionFamily.ExtremeValueMin => p[0] + p[1] * LogLogTwo,
        DistributionFamily.JohnsonUnbounded => p[0] + p[1] * Math.Sinh(-p[2] / p[3]),
        _ => throw new ArgumentException("Only families unbounded below need a median check.", nameof(family))
    };

    /// <summary>Probability of a negative draw before redrawing; zero for families bounded below.</summary>
    public static double NegativeShare(DistributionFamily family, ReadOnlySpan<double> p) => family switch
    {
        DistributionFamily.Logistic => 1 / (1 + Math.Exp(p[0] / p[1])),
        DistributionFamily.Laplace => p[0] >= 0 ? 0.5 * Math.Exp(-p[0] / p[1]) : 1 - 0.5 * Math.Exp(p[0] / p[1]),
        DistributionFamily.Cauchy => 0.5 - Math.Atan(p[0] / p[1]) / Math.PI,
        DistributionFamily.ExtremeValueMax => Math.Exp(-Math.Exp(p[0] / p[1])),
        DistributionFamily.ExtremeValueMin => -SpecialFunctions.ExpM1(-Math.Exp(-p[0] / p[1])),
        DistributionFamily.JohnsonUnbounded => SpecialFunctions.NormalCdf(p[2] + p[3] * Math.Asinh(-p[0] / p[1])),
        _ => 0
    };

    /// <summary>Location and scale of the lognormal2 behind lognormalMeanStdDev (shape 0.75).</summary>
    public static (double Location, double Scale) LognormalFromMeanStdDev(double mean, double standardDeviation)
    {
        var s2 = MeanStdDevShape * MeanStdDevShape;
        var scale = standardDeviation / (Math.Exp(s2 / 2) * Math.Sqrt(SpecialFunctions.ExpM1(s2)));
        return (mean - scale * Math.Exp(s2 / 2), scale);
    }

    private static FamilyInfo Family(DistributionFamily family, string literal, string function, string label, string hint,
        bool canBeNegative, bool isDiscrete, params FamilyParameter[] parameters) =>
        new(family, literal, function, label, hint, [.. parameters], canBeNegative, isDiscrete);

    private static string? KindProblem(FamilyParameter parameter, double value)
    {
        var noun = parameter.Noun;
        return parameter.Kind switch
        {
            _ when !double.IsFinite(value) => $"{noun} debe ser un número finito.",
            ParameterKind.Positive when value <= 0 => $"{noun} debe ser un número finito mayor que cero.",
            ParameterKind.Count when !IsWhole(value) || value < 1 || value > LargestCount =>
                $"{noun} debe ser un entero entre 1 y {LargestCount:0}.",
            ParameterKind.CountOrZero when !IsWhole(value) || value < 0 || value > LargestCount =>
                $"{noun} debe ser un entero entre 0 y {LargestCount:0}.",
            ParameterKind.Integer when !IsWhole(value) || value < int.MinValue || value > int.MaxValue =>
                $"{noun} debe ser un entero entre {int.MinValue} y {int.MaxValue}.",
            ParameterKind.Percent when value is < 0 or > 100 => $"{noun} debe estar entre 0 y 100 %.",
            ParameterKind.PositivePercent when value is <= 0 or > 100 => $"{noun} debe ser mayor que 0 % y como máximo 100 %.",
            ParameterKind.OpenFraction when value is <= 0 or >= 1 => $"{noun} debe estar entre 0 y 1, sin incluirlos.",
            _ => null
        };
    }

    private static bool IsWhole(double value) => Math.Floor(value) == value;

    private static (double, double) LognormalMoments(double location, double scale, double shape)
    {
        var s2 = shape * shape;
        return (location + scale * Math.Exp(s2 / 2), scale * scale * Math.Exp(s2) * SpecialFunctions.ExpM1(s2));
    }

    // No closed form: Simpson's rule over the standard normal, z from −12 to 12 in 4000 steps.
    private static (double, double) JohnsonBoundedMoments(double minimum, double maximum, double shape1, double shape2)
    {
        const int Steps = 4000;
        const double From = -12, To = 12;
        var h = (To - From) / Steps;
        double first = 0, second = 0;
        for (var i = 0; i <= Steps; i++)
        {
            var z = From + i * h;
            var weight = i == 0 || i == Steps ? 1 : i % 2 == 1 ? 4 : 2;
            var density = Math.Exp(-z * z / 2) / Math.Sqrt(2 * Math.PI);
            var x = minimum + (maximum - minimum) / (1 + Math.Exp(-(z - shape1) / shape2));
            first += weight * x * density;
            second += weight * x * x * density;
        }
        first *= h / 3;
        second *= h / 3;
        return (first, second - first * first);
    }

    private static string Number(double value) => value.ToString("G6", Spanish);
}
