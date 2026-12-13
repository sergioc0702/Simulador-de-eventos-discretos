using System.Globalization;
using Simulador.Application.Editing;
using Simulador.Model;
using Simulador.Infrastructure.Spreadsheets;
using Simulador.Model.Expressions;

namespace Simulador.Desktop.ViewModels;

/// <summary>
/// What the editor offers: the classic shapes, the two continuous tables and, with the same names, every
/// <see cref="DistributionFamily"/> (see <see cref="DistributionEditorViewModel.FamilyOf"/>).
/// </summary>
public enum DistributionType
{
    Constant, Uniform, Exponential, Triangular, Normal, Empirical, Expression, EmpiricalToNext, EmpiricalFromPrevious,
    Gamma, Erlang, Weibull, Lognormal, Lognormal2, LognormalMeanStdDev, LogLogistic, LogLaplace, InverseGaussian,
    PearsonT5, PearsonT6, InvertedWeibull, Pareto, JohnsonBounded, JohnsonUnbounded, Beta, Logistic, Laplace, Cauchy,
    ExtremeValueMax, ExtremeValueMin, Poisson, Binomial, Bernoulli, Geometric, NegativeBinomial, Hypergeometric,
    Logarithmic, DiscreteUniform
}

/// <summary>
/// Edits one duration as text: a distribution type plus up to four numeric parameters, or a list
/// of value:weight points for the empirical types. Build validates and reports errors in Spanish.
/// </summary>
public sealed class DistributionEditorViewModel : ObservableObject
{
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");

    private static readonly Dictionary<DistributionType, DistributionFamily> FamilyTypes =
        Enum.GetValues<DistributionFamily>().ToDictionary(family => Enum.Parse<DistributionType>(family.ToString()));

    private static readonly IReadOnlyList<Choice<DistributionType>> StandardOptions = Array.AsReadOnly(new[]
        {
            new Choice<DistributionType>(DistributionType.Constant, "Constante"),
            new Choice<DistributionType>(DistributionType.Uniform, "Uniforme"),
            new Choice<DistributionType>(DistributionType.Exponential, "Exponencial"),
            new Choice<DistributionType>(DistributionType.Triangular, "Triangular"),
            new Choice<DistributionType>(DistributionType.Normal, "Normal (sin negativos)"),
            new Choice<DistributionType>(DistributionType.Empirical, "Empírica (valores con peso)"),
            new Choice<DistributionType>(DistributionType.EmpiricalToNext, "Empírica continua (hasta el valor siguiente)"),
            new Choice<DistributionType>(DistributionType.EmpiricalFromPrevious, "Empírica continua (desde el valor anterior)")
        }
        .Concat(DistributionFamilies.All.Select(info => new Choice<DistributionType>(TypeOf(info.Family), info.Label)))
        .ToArray());

    private static readonly IReadOnlyList<Choice<DistributionType>> ProcessingOptions = Array.AsReadOnly(
        StandardOptions.Append(new Choice<DistributionType>(DistributionType.Expression, "Expresión")).ToArray());

    private Choice<DistributionType> _type;
    private string _first = "1", _second = "", _third = "", _fourth = "", _points = "";
    private bool _loading;
    private readonly bool _durations;

    public DistributionEditorViewModel(bool allowExpression = false, bool durations = true)
    {
        _durations = durations;
        TypeOptions = allowExpression ? ProcessingOptions : StandardOptions;
        _type = TypeOptions[0];
    }

    /// <summary>The family a type edits, or null for the classic shapes, the tables and the expression.</summary>
    public static DistributionFamily? FamilyOf(DistributionType type) => FamilyTypes.TryGetValue(type, out var family) ? family : null;

    private static DistributionType TypeOf(DistributionFamily family) => Enum.Parse<DistributionType>(family.ToString());

    public IReadOnlyList<Choice<DistributionType>> TypeOptions { get; }

    public Choice<DistributionType> Type
    {
        get => _type;
        set
        {
            var previous = _type.Value;
            if (!Set(ref _type, value)) return;
            if (!_loading) SuggestParameters(previous);
            foreach (var name in new[] { nameof(FirstIsTime), nameof(FirstCaption), nameof(SecondIsTime), nameof(SecondCaption), nameof(ThirdIsTime), nameof(ThirdCaption), nameof(FourthIsTime), nameof(FourthCaption), nameof(FirstLabel), nameof(SecondLabel), nameof(ThirdLabel), nameof(FourthLabel),
                         nameof(ShowFirst), nameof(ShowSecond), nameof(ShowThird), nameof(ShowFourth), nameof(ShowPoints),
                         nameof(Hint), nameof(ExpressionError), nameof(Summary), nameof(HasSummary) })
                Raise(name);
        }
    }

    public string First
    {
        get => _first;
        set
        {
            if (!Set(ref _first, value)) return;
            if (_type.Value == DistributionType.Expression) Raise(nameof(ExpressionError));
            RaiseSummary();
        }
    }

    public string ExpressionError
    {
        get
        {
            if (_type.Value != DistributionType.Expression) return "";
            try { _ = ExpressionParser.Parse(First); }
            catch (ExpressionException error) { return error.Message; }
            return "";
        }
    }
    public string Second { get => _second; set { if (Set(ref _second, value)) RaiseSummary(); } }
    public string Third { get => _third; set { if (Set(ref _third, value)) RaiseSummary(); } }
    public string Fourth { get => _fourth; set { if (Set(ref _fourth, value)) RaiseSummary(); } }
    public string Points { get => _points; set => Set(ref _points, value); }

    private FamilyInfo? Family => FamilyOf(_type.Value) is { } family ? DistributionFamilies.Info(family) : null;
    private bool IsTable => _type.Value is DistributionType.Empirical or DistributionType.EmpiricalToNext or DistributionType.EmpiricalFromPrevious;
    private int FamilyCount => Family?.Parameters.Length ?? 0;

    public bool ShowFirst => !IsTable;
    public bool ShowSecond => Family is not null ? FamilyCount >= 2
        : _type.Value is DistributionType.Uniform or DistributionType.Triangular or DistributionType.Normal or DistributionType.Exponential;
    public bool ShowThird => Family is not null ? FamilyCount >= 3 : _type.Value == DistributionType.Triangular;
    public bool ShowFourth => FamilyCount >= 4;
    public bool ShowPoints => IsTable;

    private bool IsTime(int index) => _durations && (Family is { } family
        ? index < family.Parameters.Length && family.Parameters[index].IsDuration
        : _type.Value != DistributionType.Expression && !IsTable);
    private static string Caption(string label) => label.Replace(" (s)", "", StringComparison.Ordinal);
    public bool FirstIsTime => IsTime(0);
    public string FirstCaption => FirstIsTime ? Caption(FirstLabel) : FirstLabel;
    public bool SecondIsTime => IsTime(1);
    public string SecondCaption => SecondIsTime ? Caption(SecondLabel) : SecondLabel;
    public bool ThirdIsTime => IsTime(2);
    public string ThirdCaption => ThirdIsTime ? Caption(ThirdLabel) : ThirdLabel;
    public bool FourthIsTime => IsTime(3);
    public string FourthCaption => FourthIsTime ? Caption(FourthLabel) : FourthLabel;
    public string FirstLabel => Family is { } info ? ParameterLabel(info, 0) : _type.Value switch
    {
        DistributionType.Constant => "Valor (s)",
        DistributionType.Expression => "Expresión (s)",
        DistributionType.Uniform or DistributionType.Triangular => "Mínimo (s)",
        _ => "Media (s)"
    };
    public string SecondLabel => Family is { } info ? ParameterLabel(info, 1) : _type.Value switch
    {
        DistributionType.Uniform => "Máximo (s)",
        DistributionType.Triangular => "Más probable (s)",
        DistributionType.Normal => "Desviación estándar (s)",
        DistributionType.Exponential => "Ubicación (s)",
        _ => ""
    };
    public string ThirdLabel => Family is { } info ? ParameterLabel(info, 2) : _type.Value == DistributionType.Triangular ? "Máximo (s)" : "";
    public string FourthLabel => Family is { } info ? ParameterLabel(info, 3) : "";

    private static string ParameterLabel(FamilyInfo info, int index) => index < info.Parameters.Length ? info.Parameters[index].Label : "";

    public string Hint => Family is { } info ? info.Hint : _type.Value switch
    {
        DistributionType.Constant => "Siempre el mismo tiempo.",
        DistributionType.Expression => "Calcula los segundos al empezar el proceso, por ejemplo pieza.peso * 2.",
        DistributionType.Uniform => "Cualquier valor entre el mínimo y el máximo, con igual probabilidad.",
        DistributionType.Exponential => "Tiempos al azar con esa media: muchos cortos y pocos largos. La ubicación suma un mínimo fijo (0 si no hay).",
        DistributionType.Triangular => "Útil con mínimo, valor más probable y máximo estimados.",
        DistributionType.Normal => "Alrededor de la media. Los valores negativos se vuelven a sortear.",
        DistributionType.EmpiricalToNext =>
            "Escribe valor:peso de menor a mayor. Cada peso se reparte entre su valor y el siguiente; la última fila da su valor exacto.",
        DistributionType.EmpiricalFromPrevious =>
            "Escribe valor:peso de menor a mayor. Cada peso se reparte entre el valor anterior (cero antes de la primera fila) y el suyo.",
        _ => "Escribe valor:peso separados por punto y coma, por ejemplo 2:1; 5:3."
    };

    public bool HasSummary => Summary.Length > 0;

    private void RaiseSummary()
    {
        Raise(nameof(Summary));
        Raise(nameof(HasSummary));
    }

    /// <summary>
    /// For a family: its mean and spread with the parameters as typed, the share of negative draws a time
    /// redraws, or what is wrong. Empty for the other types and while a field is not a number.
    /// </summary>
    public string Summary
    {
        get
        {
            if (Family is not { } info) return "";
            var values = new double[info.Parameters.Length];
            var texts = new[] { First, Second, Third, Fourth };
            for (var i = 0; i < values.Length; i++)
                if (!TryReal(texts[i], out values[i])) return "";
            if (DistributionFamilies.Problem(info.Family, values, forTimes: true) is { } problem) return $"Revisa: {problem}";
            var (mean, variance) = DistributionFamilies.Moments(info.Family, values);
            var text = double.IsNaN(mean) ? "La media no existe: los promedios de la simulación no se estabilizan"
                : double.IsPositiveInfinity(mean) ? "Media infinita: los promedios de la simulación no se estabilizan"
                : $"Media {Number(mean)} s · desviación {(double.IsPositiveInfinity(variance) ? "infinita" : Number(Math.Sqrt(variance)) + " s")}";
            var share = DistributionFamilies.NegativeShare(info.Family, values);
            if (share >= 0.00005)
                text += $" · se vuelven a sortear el {Number(share * 100)} % de los valores por ser negativos, así que el tiempo medio es mayor";
            return text + ".";
        }
    }

    internal string ImportSpreadsheet(SpreadsheetTable table)
    {
        var result = EmpiricalSpreadsheet.Import(table);
        Load(result.Distribution);
        return result.Note;
    }

    internal SpreadsheetTable ExportSpreadsheet() =>
        Build("Distribución") is EmpiricalDistribution empirical ? EmpiricalSpreadsheet.Export(empirical) :
        throw new ArgumentException("Selecciona una distribución empírica para exportar sus valores y pesos.");

    public void Load(Distribution distribution)
    {
        _loading = true;
        try
        {
            var (type, first, second, third, fourth, points) = distribution switch
            {
                ConstantDistribution c => (DistributionType.Constant, Format(c.Value), "", "", "", ""),
                ExpressionDistribution e => (DistributionType.Expression, e.Text, "", "", "", ""),
                UniformDistribution u => (DistributionType.Uniform, Format(u.Minimum), Format(u.Maximum), "", "", ""),
                ExponentialDistribution e => (DistributionType.Exponential, Format(e.Mean), Format(e.Location), "", "", ""),
                TriangularDistribution t => (DistributionType.Triangular, Format(t.Minimum), Format(t.Mode), Format(t.Maximum), "", ""),
                NormalDistribution n => (DistributionType.Normal, Format(n.Mean), Format(n.StandardDeviation), "", "", ""),
                EmpiricalDistribution x => (x.Interpolation switch
                    {
                        EmpiricalInterpolation.ToNext => DistributionType.EmpiricalToNext,
                        EmpiricalInterpolation.FromPrevious => DistributionType.EmpiricalFromPrevious,
                        _ => DistributionType.Empirical
                    }, "", "", "", "", string.Join("; ", x.Points.Select(point => $"{Format(point.Value)}:{Format(point.Weight)}"))),
                ParametricDistribution p => (TypeOf(p.Family), Parameter(p, 0), Parameter(p, 1), Parameter(p, 2), Parameter(p, 3), ""),
                _ => throw new ArgumentException("Distribución no compatible con el editor.")
            };
            Select(type);
            (First, Second, Third, Fourth, Points) = (first, second, third, fourth, points);
        }
        finally { _loading = false; }
    }

    private static string Parameter(ParametricDistribution distribution, int index) =>
        index < distribution.Parameters.Count ? Format(distribution.Parameters[index]) : "";

    public Distribution Build(string label) => Build(_type.Value, label);

    private double ReadValue(string value, string label) => _durations
        ? EditorNumber.Duration(value, label) : EditorNumber.Time(value, label);

    private Distribution Build(DistributionType type, string label)
    {
        double Time(string text, string part) => ReadValue(text, $"{label} · {part}");
        if (FamilyOf(type) is { } family) return BuildFamily(DistributionFamilies.Info(family), label);
        switch (type)
        {
            case DistributionType.Constant:
                return new ConstantDistribution(ReadValue(First, label));
            case DistributionType.Uniform:
            {
                var min = Time(First, "mínimo");
                var max = Time(Second, "máximo");
                if (min > max) throw new ArgumentException($"{label}: el mínimo no puede ser mayor que el máximo.");
                return new UniformDistribution(min, max);
            }
            case DistributionType.Exponential:
            {
                var mean = Time(First, "media");
                if (mean <= 0) throw new ArgumentException($"{label}: la media de la exponencial debe ser mayor que cero.");
                var location = string.IsNullOrWhiteSpace(Second) ? 0 : Time(Second, "ubicación");
                return new ExponentialDistribution(mean) { Location = location };
            }
            case DistributionType.Triangular:
            {
                var min = Time(First, "mínimo");
                var mode = Time(Second, "más probable");
                var max = Time(Third, "máximo");
                if (min > mode || mode > max || min >= max)
                    throw new ArgumentException($"{label}: se necesita mínimo ≤ más probable ≤ máximo, con mínimo menor que máximo.");
                return new TriangularDistribution(min, mode, max);
            }
            case DistributionType.Normal:
            {
                var mean = Time(First, "media");
                var deviation = Time(Second, "desviación estándar");
                if (mean <= 0) throw new ArgumentException($"{label}: la media de la normal debe ser mayor que cero.");
                return new NormalDistribution(mean, deviation);
            }
            case DistributionType.Expression:
                if (ExpressionError is { Length: > 0 } error) throw new ArgumentException($"{label}: {error}");
                return new ExpressionDistribution(First);
            case DistributionType.EmpiricalToNext:
                return BuildEmpirical(label, EmpiricalInterpolation.ToNext);
            case DistributionType.EmpiricalFromPrevious:
                return BuildEmpirical(label, EmpiricalInterpolation.FromPrevious);
            default:
                return BuildEmpirical(label, EmpiricalInterpolation.None);
        }
    }

    private ParametricDistribution BuildFamily(FamilyInfo info, string label)
    {
        var texts = new[] { First, Second, Third, Fourth };
        var values = new double[info.Parameters.Length];
        for (var i = 0; i < values.Length; i++)
            values[i] = EditorNumber.Real(texts[i], $"{label} · {info.Parameters[i].Label}");
        if (DistributionFamilies.Problem(info.Family, values, forTimes: true) is { } problem)
            throw new ArgumentException($"{label}: {problem}");
        return new ParametricDistribution(info.Family, values);
    }

    private EmpiricalDistribution BuildEmpirical(string label, EmpiricalInterpolation interpolation)
    {
        var format = $"{label}: escribe valor:peso separados por punto y coma, por ejemplo 2:1; 5:3.";
        var entries = (Points ?? "").Split([';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (entries.Length == 0) throw new ArgumentException(format);
        var points = new EmpiricalPoint[entries.Length];
        for (var i = 0; i < entries.Length; i++)
        {
            var parts = entries[i].Split(':', StringSplitOptions.TrimEntries);
            if (parts.Length != 2) throw new ArgumentException(format);
            points[i] = new EmpiricalPoint(ReadValue(parts[0], $"{label} · valor {i + 1}"),
                EditorNumber.Time(parts[1], $"{label} · peso {i + 1}"));
        }
        var total = points.Sum(point => point.Weight);
        if (!double.IsFinite(total) || total <= 0)
            throw new ArgumentException($"{label}: al menos un peso debe ser mayor que cero.");
        if (interpolation != EmpiricalInterpolation.None && points.Zip(points.Skip(1)).Any(pair => pair.Second.Value < pair.First.Value))
            throw new ArgumentException($"{label}: en una tabla continua los valores van de menor a mayor; ordena las filas.");
        return new EmpiricalDistribution(points) { Interpolation = interpolation };
    }

    // When the type changes, propose parameters around the current average so the user starts
    // from a valid, comparable distribution instead of empty fields.
    private void SuggestParameters(DistributionType previous)
    {
        var center = EstimateCenter(previous);
        string F(double value) => Format(Math.Round(value, 6));
        var positive = center > 0 ? center : 1;
        if (FamilyOf(_type.Value) is { } family)
        {
            // Twelve significant digits keep the text short without turning a small percentage into zero.
            var values = SuggestFamily(family, positive);
            var texts = new string[4];
            for (var i = 0; i < 4; i++)
                texts[i] = i >= values.Length ? ""
                    : Format(double.Parse(values[i].ToString("G12", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture));
            (First, Second, Third, Fourth) = (texts[0], texts[1], texts[2], texts[3]);
            return;
        }
        switch (_type.Value)
        {
            case DistributionType.Constant:
            case DistributionType.Expression:
                First = F(center);
                break;
            case DistributionType.Uniform: First = F(center * 0.5); Second = F(center * 1.5); break;
            case DistributionType.Exponential: First = F(positive); Second = "0"; break;
            case DistributionType.Triangular:
                First = F(positive * 0.5); Second = F(positive); Third = F(positive * 1.5); break;
            case DistributionType.Normal:
                First = F(positive); Second = F(positive * 0.1); break;
            case DistributionType.Empirical: Points = $"{F(center)}:1"; break;
            case DistributionType.EmpiricalToNext: Points = $"{F(positive * 0.5)}:1; {F(positive * 1.5)}:0"; break;
            case DistributionType.EmpiricalFromPrevious: Points = $"{F(positive * 0.5)}:0; {F(positive * 1.5)}:1"; break;
        }
    }

    /// <summary>Parameters of a family whose mean (or center, for Cauchy) is <paramref name="c"/> &gt; 0.</summary>
    private static double[] SuggestFamily(DistributionFamily family, double c)
    {
        const double EulerGamma = 0.5772156649015329;
        switch (family)
        {
            case DistributionFamily.Lognormal: return [0, Math.Log(c) - 0.125, 0.5];
            case DistributionFamily.LognormalMeanStdDev: return [c, 0.3 * c];
            case DistributionFamily.InverseGaussian: return [0, c, 4 * c];
            case DistributionFamily.Pareto: return [c * 2 / 3, 3];
            case DistributionFamily.JohnsonBounded: return [c * 0.5, c * 1.5, 0, 1];
            case DistributionFamily.JohnsonUnbounded: return [c, c * 0.1, 0, 2];
            case DistributionFamily.Beta: return [c * 0.5, c * 1.5, 2, 2];
            case DistributionFamily.Logistic or DistributionFamily.Laplace or DistributionFamily.Cauchy: return [c, c * 0.1];
            case DistributionFamily.ExtremeValueMax: return [c - 0.1 * c * EulerGamma, 0.1 * c];
            case DistributionFamily.ExtremeValueMin: return [c + 0.1 * c * EulerGamma, 0.1 * c];
            case DistributionFamily.Poisson: return [Math.Min(c, DistributionFamilies.LargestCount)];
            case DistributionFamily.Binomial: return [Math.Clamp(Math.Round(2 * c), 1, DistributionFamilies.LargestCount), 50];
            case DistributionFamily.Bernoulli: return [50, 1.5 * c, 0.5 * c];
            case DistributionFamily.Geometric: return [100 / (c + 1)];
            case DistributionFamily.NegativeBinomial: return [2, 200 / (2 + c)];
            case DistributionFamily.Hypergeometric:
            {
                var population = Math.Clamp(4 * Math.Ceiling(c), 2, DistributionFamilies.LargestCount);
                return [Math.Clamp(Math.Round(2 * c), 0, population), Math.Floor(population / 2), population];
            }
            case DistributionFamily.Logarithmic: return [LogarithmicTheta(c)];
            case DistributionFamily.DiscreteUniform:
            {
                var low = Math.Min(Math.Floor(c * 0.5), int.MaxValue);
                return [low, Math.Min(Math.Max(low, Math.Ceiling(c * 1.5)), int.MaxValue)];
            }
        }
        // Location, scale and shapes: a fixed shape with scale 1 gives a mean that the scale multiplies.
        var unit = DistributionFamilies.Example(family);
        unit[0] = 0;
        unit[1] = 1;
        if (family is DistributionFamily.Gamma or DistributionFamily.Erlang) unit[2] = 2;
        var mean = DistributionFamilies.Moments(family, unit).Mean;
        unit[1] = c / mean;
        return unit;
    }

    /// <summary>θ whose logarithmic mean −θ / ((1 − θ) ln(1 − θ)) is <paramref name="mean"/>; means at or below 1 give a small θ.</summary>
    private static double LogarithmicTheta(double mean)
    {
        static double Mean(double theta) => -theta / ((1 - theta) * SpecialFunctions.Log1P(-theta));
        if (mean <= Mean(0.01)) return 0.01;
        double low = 0.01, high = 1 - 1e-12;
        for (var i = 0; i < 200 && high - low > 1e-15; i++)
        {
            var middle = (low + high) / 2;
            if (Mean(middle) < mean) low = middle; else high = middle;
        }
        return (low + high) / 2;
    }

    private double EstimateCenter(DistributionType previous)
    {
        double? Parse(string text)
        {
            try { return ReadValue(text, "valor"); }
            catch (ArgumentException) { return null; }
        }
        Distribution? built;
        try { built = Build(previous, "valor"); }
        catch (ArgumentException) { built = null; }
        if (built is not null && MeanOf(built) is { } mean && double.IsFinite(mean)) return mean;
        return FamilyOf(previous) is null && !IsTableType(previous) ? Parse(First) ?? 1 : 1;
    }

    private static bool IsTableType(DistributionType type) =>
        type is DistributionType.Empirical or DistributionType.EmpiricalToNext or DistributionType.EmpiricalFromPrevious;

    private static double? MeanOf(Distribution distribution)
    {
        switch (distribution)
        {
            case ConstantDistribution c: return c.Value;
            case UniformDistribution u: return (u.Minimum + u.Maximum) / 2;
            case ExponentialDistribution e: return e.Location + e.Mean;
            case TriangularDistribution t: return (t.Minimum + t.Mode + t.Maximum) / 3;
            case NormalDistribution n: return n.Mean;
            case ParametricDistribution p: return DistributionFamilies.Moments(p.Family, p.AsSpan()).Mean;
            case EmpiricalDistribution x:
            {
                var points = x.Points;
                double total = 0, weighted = 0;
                for (var i = 0; i < points.Count; i++)
                {
                    var value = x.Interpolation switch
                    {
                        EmpiricalInterpolation.ToNext when i + 1 < points.Count => (points[i].Value + points[i + 1].Value) / 2,
                        EmpiricalInterpolation.FromPrevious => ((i > 0 ? points[i - 1].Value : 0) + points[i].Value) / 2,
                        _ => points[i].Value
                    };
                    total += points[i].Weight;
                    weighted += points[i].Weight * value;
                }
                return total > 0 ? weighted / total : null;
            }
            default: return null;
        }
    }

    private static bool TryReal(string text, out double value)
    {
        try
        {
            value = EditorNumber.Real(text, "valor");
            return true;
        }
        catch (ArgumentException)
        {
            value = 0;
            return false;
        }
    }

    private void Select(DistributionType type) => Type = TypeOptions.Single(option => option.Value == type);
    private static string Format(double value) => value.ToString("R", CultureInfo.InvariantCulture);
    private static string Number(double value) =>
        Math.Abs(value) >= 1000 ? value.ToString("N0", Spanish) : value.ToString("G4", Spanish);
}
