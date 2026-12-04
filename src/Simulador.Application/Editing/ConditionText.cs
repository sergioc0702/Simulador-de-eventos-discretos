using System.Globalization;
using Simulador.Model;
using Simulador.Model.Expressions;

namespace Simulador.Application.Editing;

/// <summary>
/// A route condition written «atributo operador número», such as «peso > 10» or «largo ≤ 2,5»; an
/// empty text is the route taken otherwise. Operators: &lt; &lt;= ≤ &gt; &gt;= ≥ = == != &lt;&gt; ≠. Messages are for the editor.
/// </summary>
public static class ConditionText
{
    public const string Label = "Condición";
    private const string Example = "escribe atributo, operador y número, por ejemplo peso > 10; déjala vacía para «en otro caso».";
    private const string Operators = "<>=!≤≥≠";

    private static readonly Dictionary<string, Comparison> Comparisons = new(StringComparer.Ordinal)
    {
        ["<"] = Comparison.Less, ["<="] = Comparison.LessOrEqual, ["≤"] = Comparison.LessOrEqual,
        [">"] = Comparison.Greater, [">="] = Comparison.GreaterOrEqual, ["≥"] = Comparison.GreaterOrEqual,
        ["="] = Comparison.Equal, ["=="] = Comparison.Equal,
        ["!="] = Comparison.NotEqual, ["<>"] = Comparison.NotEqual, ["≠"] = Comparison.NotEqual
    };

    /// <param name="label">The field the messages name, such as the condition of one connection.</param>
    public static AttributeCondition? Parse(string text, string label = Label)
    {
        var trimmed = (text ?? "").Trim();
        if (trimmed.Length == 0) return null;
        var start = trimmed.IndexOfAny(Operators.ToCharArray());
        if (start <= 0) throw new ArgumentException($"{label}: {Example}");
        var end = start;
        while (end < trimmed.Length && Operators.Contains(trimmed[end])) end++;
        var (name, symbol, number) = (trimmed[..start].Trim(), trimmed[start..end], trimmed[end..].Trim());
        if (number.Length == 0) throw new ArgumentException($"{label}: {Example}");
        if (!AttributeAssignment.IsName(name))
            throw new ArgumentException($"{label}: «{name}» no es un nombre de atributo; empieza con una letra y usa letras, números o _.");
        if (!Comparisons.TryGetValue(symbol, out var comparison))
            throw new ArgumentException($"{label}: «{symbol}» no es un operador; usa <, <=, >, >=, = o !=.");
        if ((number.Contains(',') && number.Contains('.'))
            || !double.TryParse(number.Replace(',', '.'), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
            || !double.IsFinite(value))
            throw new ArgumentException($"{label}: «{number}» no es un número; usa coma o punto decimal, sin separadores de miles.");
        return new AttributeCondition(name, comparison, value);
    }

    public static RouteDefinition Read(RouteDefinition route, string text, string label)
    {
        try { return route with { Condition = Parse(text, label) }; }
        catch (ArgumentException)
        {
            try { _ = ExpressionParser.Parse(text); }
            catch (ExpressionException error) { throw new ArgumentException($"{label}: {error.Message}", error); }
            return route with { ConditionExpression = new ExpressionDefinition(text) };
        }
    }

    public static string? Format(AttributeCondition? condition) => condition is null
        ? null
        : string.Create(CultureInfo.InvariantCulture, $"{condition.Attribute} {Symbol(condition.Comparison)} {condition.Value:R}");

    public static string Symbol(Comparison comparison) => comparison switch
    {
        Comparison.Less => "<",
        Comparison.LessOrEqual => "≤",
        Comparison.Greater => ">",
        Comparison.GreaterOrEqual => "≥",
        Comparison.Equal => "=",
        _ => "≠"
    };
}
