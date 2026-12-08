using System.Globalization;
using System.Text.RegularExpressions;

namespace Simulador.Application.Analysis;

/// <summary>
/// Observed times to fit a distribution to: between <see cref="MinimumCount"/> and <see cref="MaximumCount"/>
/// finite, nonnegative values, kept sorted. Pasted text may separate values with line breaks, tabs,
/// semicolons or spaces and use a decimal comma or point, without thousands separators. Messages are for
/// the editor.
/// </summary>
public sealed partial class FitData
{
    public const int MinimumCount = 5;
    public const int MaximumCount = 100_000;

    private static readonly char[] Separators = ['\n', '\r', '\t', ';', ' ', ' '];
    private static readonly NumberFormatInfo Grouped = new() { NumberGroupSeparator = " ", NumberGroupSizes = [3] };

    private readonly double[] _sorted;

    private FitData(double[] sorted)
    {
        _sorted = sorted;
        Sorted = Array.AsReadOnly(sorted);
        var sum = 0d;
        foreach (var value in sorted) sum += value;
        Mean = sum / sorted.Length;
        var squares = 0d;
        foreach (var value in sorted) squares += (value - Mean) * (value - Mean);
        StandardDeviation = Math.Sqrt(squares / (sorted.Length - 1));
        HasZeros = sorted[0] == 0;
        AllIntegers = Array.TrueForAll(sorted, value => Math.Floor(value) == value);
        AllEqual = sorted[0] == sorted[^1];
    }

    /// <summary>The values from smallest to largest.</summary>
    public IReadOnlyList<double> Sorted { get; }

    public int Count => _sorted.Length;

    public double Mean { get; }

    /// <summary>Sample standard deviation, dividing by n − 1.</summary>
    public double StandardDeviation { get; }

    public double Minimum => _sorted[0];

    public double Maximum => _sorted[^1];

    public bool HasZeros { get; }

    public bool AllIntegers { get; }

    public bool AllEqual { get; }

    /// <summary>The sorted values themselves, for the estimators, which only read them.</summary>
    internal double[] Values => _sorted;

    public static FitData Parse(string text)
    {
        var tokens = (text ?? "").Split(Separators, StringSplitOptions.RemoveEmptyEntries);
        var values = new double[tokens.Length];
        for (var i = 0; i < tokens.Length; i++) values[i] = Read(tokens[i]);
        return Checked(values, tokens);
    }

    public static FitData From(IEnumerable<double> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return Checked([.. values], null);
    }

    private static FitData Checked(double[] values, string[]? texts)
    {
        for (var i = 0; i < values.Length; i++)
        {
            var value = values[i];
            var text = texts?[i] ?? value.ToString("R", CultureInfo.InvariantCulture);
            if (!double.IsFinite(value)) throw new ArgumentException($"«{text}» no es un número finito.");
            if (value < 0) throw new ArgumentException($"«{text}» es negativo: los tiempos no pueden ser negativos.");
            values[i] = value + 0d; // −0 becomes 0
        }
        if (values.Length is < MinimumCount or > MaximumCount)
            throw new ArgumentException(
                $"Pega entre {MinimumCount} y {MaximumCount.ToString("N0", Grouped)} valores; hay {values.Length.ToString("N0", Grouped)}.");
        Array.Sort(values);
        return new FitData(values);
    }

    private static double Read(string token)
    {
        if (Number().IsMatch(token))
            return double.Parse(token.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture);
        if (NotFinite().IsMatch(token)) return double.NaN;
        throw new ArgumentException(
            $"No se entiende «{token}» como número: separa los valores con saltos de línea, tabuladores, punto y coma o espacios, " +
            "y usa coma o punto decimal sin separador de miles.");
    }

    // ASCII digits only: \d would also take other scripts' digits, which double.Parse refuses.
    [GeneratedRegex(@"^[+-]?([0-9]+([.,][0-9]*)?|[.,][0-9]+)([eE][+-]?[0-9]+)?$", RegexOptions.CultureInvariant)]
    private static partial Regex Number();

    [GeneratedRegex(@"^[+-]?(NaN|Infinity)$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex NotFinite();
}
