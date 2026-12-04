using System.Globalization;
using Simulador.Application.Editing;
using Simulador.Model;
using Simulador.Model.Expressions;

namespace Simulador.Desktop.ViewModels;

public enum DistributionType { Constant, Uniform, Exponential, Triangular, Normal, Empirical, Expression }

/// <summary>
/// Edits one duration as text: a distribution type plus up to three numeric parameters, or a list
/// of value:weight points for the empirical type. Build validates and reports errors in Spanish.
/// </summary>
public sealed class DistributionEditorViewModel : ObservableObject
{
    private Choice<DistributionType> _type;
    private string _first = "1", _second = "", _third = "", _points = "";
    private bool _loading;

    private static readonly IReadOnlyList<Choice<DistributionType>> StandardOptions = Array.AsReadOnly(new[]
    {
        new Choice<DistributionType>(DistributionType.Constant, "Constante"),
        new Choice<DistributionType>(DistributionType.Uniform, "Uniforme"),
        new Choice<DistributionType>(DistributionType.Exponential, "Exponencial"),
        new Choice<DistributionType>(DistributionType.Triangular, "Triangular"),
        new Choice<DistributionType>(DistributionType.Normal, "Normal (sin negativos)"),
        new Choice<DistributionType>(DistributionType.Empirical, "Empírica (valores con peso)")
    });

    private static readonly IReadOnlyList<Choice<DistributionType>> ProcessingOptions = Array.AsReadOnly(
        StandardOptions.Append(new Choice<DistributionType>(DistributionType.Expression, "Expresión")).ToArray());

    public DistributionEditorViewModel(bool allowExpression = false)
    {
        TypeOptions = allowExpression ? ProcessingOptions : StandardOptions;
        _type = TypeOptions[0];
    }

    public IReadOnlyList<Choice<DistributionType>> TypeOptions { get; }

    public Choice<DistributionType> Type
    {
        get => _type;
        set
        {
            var previous = _type.Value;
            if (!Set(ref _type, value)) return;
            if (!_loading) SuggestParameters(previous);
            foreach (var name in new[] { nameof(FirstLabel), nameof(SecondLabel), nameof(ThirdLabel), nameof(ShowFirst),
                         nameof(ShowSecond), nameof(ShowThird), nameof(ShowPoints), nameof(Hint), nameof(ExpressionError) })
                Raise(name);
        }
    }

    public string First
    {
        get => _first;
        set { if (Set(ref _first, value) && _type.Value == DistributionType.Expression) Raise(nameof(ExpressionError)); }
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
    public string Second { get => _second; set => Set(ref _second, value); }
    public string Third { get => _third; set => Set(ref _third, value); }
    public string Points { get => _points; set => Set(ref _points, value); }

    public bool ShowFirst => _type.Value != DistributionType.Empirical;
    public bool ShowSecond => _type.Value is DistributionType.Uniform or DistributionType.Triangular or DistributionType.Normal;
    public bool ShowThird => _type.Value == DistributionType.Triangular;
    public bool ShowPoints => _type.Value == DistributionType.Empirical;

    public string FirstLabel => _type.Value switch
    {
        DistributionType.Constant => "Valor (s)",
        DistributionType.Expression => "Expresión (s)",
        DistributionType.Uniform or DistributionType.Triangular => "Mínimo (s)",
        _ => "Media (s)"
    };
    public string SecondLabel => _type.Value switch
    {
        DistributionType.Uniform => "Máximo (s)",
        DistributionType.Triangular => "Más probable (s)",
        DistributionType.Normal => "Desviación estándar (s)",
        _ => ""
    };
    public string ThirdLabel => _type.Value == DistributionType.Triangular ? "Máximo (s)" : "";
    public string Hint => _type.Value switch
    {
        DistributionType.Constant => "Siempre el mismo tiempo.",
        DistributionType.Expression => "Calcula los segundos al empezar el proceso, por ejemplo pieza.peso * 2.",
        DistributionType.Uniform => "Cualquier valor entre el mínimo y el máximo, con igual probabilidad.",
        DistributionType.Exponential => "Tiempos al azar con esa media: muchos cortos y pocos largos.",
        DistributionType.Triangular => "Útil con mínimo, valor más probable y máximo estimados.",
        DistributionType.Normal => "Alrededor de la media. Los valores negativos se vuelven a sortear.",
        _ => "Escribe valor:peso separados por punto y coma, por ejemplo 2:1; 5:3."
    };

    public void Load(Distribution distribution)
    {
        _loading = true;
        try
        {
            var (type, first, second, third, points) = distribution switch
            {
                ConstantDistribution c => (DistributionType.Constant, Format(c.Value), "", "", ""),
                ExpressionDistribution e => (DistributionType.Expression, e.Text, "", "", ""),
                UniformDistribution u => (DistributionType.Uniform, Format(u.Minimum), Format(u.Maximum), "", ""),
                ExponentialDistribution e => (DistributionType.Exponential, Format(e.Mean), "", "", ""),
                TriangularDistribution t => (DistributionType.Triangular, Format(t.Minimum), Format(t.Mode), Format(t.Maximum), ""),
                NormalDistribution n => (DistributionType.Normal, Format(n.Mean), Format(n.StandardDeviation), "", ""),
                EmpiricalDistribution x => (DistributionType.Empirical, "", "", "",
                    string.Join("; ", x.Points.Select(point => $"{Format(point.Value)}:{Format(point.Weight)}"))),
                _ => throw new ArgumentException("Distribución no compatible con el editor.")
            };
            Select(type);
            (First, Second, Third, Points) = (first, second, third, points);
        }
        finally { _loading = false; }
    }

    public Distribution Build(string label)
    {
        double Time(string text, string part) => EditorNumber.Time(text, $"{label} · {part}");
        switch (_type.Value)
        {
            case DistributionType.Constant:
                return new ConstantDistribution(EditorNumber.Time(First, label));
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
                return new ExponentialDistribution(mean);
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
            default:
                return BuildEmpirical(label);
        }
    }

    private EmpiricalDistribution BuildEmpirical(string label)
    {
        var format = $"{label}: escribe valor:peso separados por punto y coma, por ejemplo 2:1; 5:3.";
        var entries = (Points ?? "").Split([';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (entries.Length == 0) throw new ArgumentException(format);
        var points = new EmpiricalPoint[entries.Length];
        for (var i = 0; i < entries.Length; i++)
        {
            var parts = entries[i].Split(':', StringSplitOptions.TrimEntries);
            if (parts.Length != 2) throw new ArgumentException(format);
            points[i] = new EmpiricalPoint(EditorNumber.Time(parts[0], $"{label} · valor {i + 1}"),
                EditorNumber.Time(parts[1], $"{label} · peso {i + 1}"));
        }
        var total = points.Sum(point => point.Weight);
        if (!double.IsFinite(total) || total <= 0)
            throw new ArgumentException($"{label}: al menos un peso debe ser mayor que cero.");
        return new EmpiricalDistribution(points);
    }

    // When the type changes, propose parameters around the current average so the user starts
    // from a valid, comparable distribution instead of empty fields.
    private void SuggestParameters(DistributionType previous)
    {
        var center = EstimateCenter(previous);
        string F(double value) => Format(Math.Round(value, 6));
        switch (_type.Value)
        {
            case DistributionType.Constant:
            case DistributionType.Expression:
                First = F(center);
                break;
            case DistributionType.Uniform: First = F(center * 0.5); Second = F(center * 1.5); break;
            case DistributionType.Exponential: First = F(center > 0 ? center : 1); break;
            case DistributionType.Triangular:
                if (center <= 0) center = 1;
                First = F(center * 0.5); Second = F(center); Third = F(center * 1.5); break;
            case DistributionType.Normal:
                if (center <= 0) center = 1;
                First = F(center); Second = F(center * 0.1); break;
            case DistributionType.Empirical: Points = $"{F(center)}:1"; break;
        }
    }

    private double EstimateCenter(DistributionType previous)
    {
        static double? Parse(string text)
        {
            try { return EditorNumber.Time(text, "valor"); }
            catch (ArgumentException) { return null; }
        }
        return previous switch
        {
            DistributionType.Uniform when Parse(First) is { } a && Parse(Second) is { } b => (a + b) / 2,
            DistributionType.Triangular when Parse(First) is { } a && Parse(Second) is { } c && Parse(Third) is { } b => (a + b + c) / 3,
            DistributionType.Empirical => 1,
            _ => Parse(First) ?? 1
        };
    }

    private void Select(DistributionType type) => Type = TypeOptions.Single(option => option.Value == type);
    private static string Format(double value) => value.ToString("R", CultureInfo.InvariantCulture);
}
