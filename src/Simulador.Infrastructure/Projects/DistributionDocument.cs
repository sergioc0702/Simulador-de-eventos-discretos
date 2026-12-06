using System.Text.Json;
using System.Text.Json.Serialization;
using Simulador.Model;

namespace Simulador.Infrastructure.Projects;

internal enum DistributionKind { Constant, Uniform, Exponential, Triangular, Normal, Empirical, Expression, Family }

/// <summary>
/// Wire form of a duration. Version 1–2 files store a bare number (<see cref="IsBareNumber"/>);
/// version 3 stores an object with a type literal and its named numbers. Version 11 adds the parametric
/// families (<see cref="Family"/>), the exponential location and the empirical interpolation. The mapper
/// checks which form the file's version allows and which numbers each type needs.
/// </summary>
[JsonConverter(typeof(DistributionDocumentConverter))]
internal sealed class DistributionDocument
{
    public bool IsBareNumber { get; init; }
    public DistributionKind? Type { get; init; }
    /// <summary>Set when <see cref="Type"/> is <see cref="DistributionKind.Family"/>.</summary>
    public DistributionFamily? Family { get; init; }
    public string? Text { get; init; }
    public PointDocument[]? Points { get; init; }
    /// <summary>"toNext" or "fromPrevious"; absent for a table of exact values.</summary>
    public string? Interpolation { get; init; }

    /// <summary>The numeric members in writing order, by wire name; a bare number is "value".</summary>
    public IReadOnlyList<KeyValuePair<string, double>> Numbers { get; init; } = [];

    /// <summary>Names of the members present besides the type, in wire spelling, for exact per-type checks.</summary>
    public IReadOnlySet<string> Present { get; init; } = new HashSet<string>();

    public double Number(string name) => Numbers.First(pair => pair.Key == name).Value;
}

internal sealed record PointDocument(double Value, double Weight);

/// <summary>Strict hand-written reader: same rules as the rest of the format (no unknown,
/// duplicate or null members, case-sensitive names, numbers only where numbers belong).</summary>
internal sealed class DistributionDocumentConverter : JsonConverter<DistributionDocument>
{
    private static readonly Dictionary<string, DistributionKind> Kinds = new(StringComparer.Ordinal)
    {
        ["constant"] = DistributionKind.Constant,
        ["uniform"] = DistributionKind.Uniform,
        ["exponential"] = DistributionKind.Exponential,
        ["triangular"] = DistributionKind.Triangular,
        ["normal"] = DistributionKind.Normal,
        ["empirical"] = DistributionKind.Empirical
    };

    internal const string ToNext = "toNext";
    internal const string FromPrevious = "fromPrevious";

    /// <summary>Every numeric member a distribution may carry: the classic ones and those of the families.</summary>
    private static readonly HashSet<string> NumberNames = new(
        new[] { "value", "min", "max", "mode", "mean", "stdDev", "location" }
            .Concat(DistributionFamilies.All.SelectMany(info => info.Parameters.Select(parameter => parameter.Name))),
        StringComparer.Ordinal);

    internal static string Literal(DistributionDocument document) => document.Type switch
    {
        DistributionKind.Expression => "expression",
        DistributionKind.Family => DistributionFamilies.Info(document.Family!.Value).Literal,
        { } kind => Kinds.First(pair => pair.Value == kind).Key,
        null => "sin tipo"
    };

    public override DistributionDocument Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new DistributionDocument { IsBareNumber = true, Numbers = [new("value", reader.GetDouble())] };
        if (reader.TokenType != JsonTokenType.StartObject)
            throw new JsonException("Se esperaba un número o un objeto de distribución.");

        var present = new HashSet<string>(StringComparer.Ordinal);
        DistributionKind? type = null;
        DistributionFamily? family = null;
        var numbers = new List<KeyValuePair<string, double>>();
        PointDocument[]? points = null;
        string? text = null, interpolation = null;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var name = reader.GetString()!;
            if (!present.Add(name)) throw new JsonException($"Propiedad duplicada en la distribución: {name}.");
            reader.Read();
            switch (name)
            {
                case "type":
                    if (reader.TokenType != JsonTokenType.String) throw UnknownType();
                    var literal = reader.GetString()!;
                    if (Kinds.TryGetValue(literal, out var kind)) type = kind;
                    else if (DistributionFamilies.All.FirstOrDefault(info => info.Literal == literal) is { } info)
                    {
                        type = DistributionKind.Family;
                        family = info.Family;
                    }
                    else throw UnknownType();
                    break;
                case "kind":
                    if (reader.TokenType != JsonTokenType.String || reader.GetString() != "expression")
                        throw new JsonException("kind debe ser «expression».");
                    type = DistributionKind.Expression;
                    break;
                case "text":
                    if (reader.TokenType != JsonTokenType.String) throw new JsonException("text debe ser una expresión escrita.");
                    text = reader.GetString();
                    break;
                case "interpolation":
                    interpolation = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                    if (interpolation is not (ToNext or FromPrevious))
                        throw new JsonException($"interpolation debe ser «{ToNext}» o «{FromPrevious}».");
                    break;
                case "points": points = ReadPoints(ref reader); break;
                default:
                    if (!NumberNames.Contains(name)) throw new JsonException($"Propiedad desconocida en la distribución: {name}.");
                    numbers.Add(new(name, Number(ref reader, name)));
                    break;
            }
        }
        if (present.Contains("kind") && present.Contains("type"))
            throw new JsonException("Usa solo kind o type para indicar la distribución.");
        present.Remove("type");
        present.Remove("kind");
        return new DistributionDocument
        {
            Type = type, Family = family, Numbers = numbers, Points = points, Text = text, Interpolation = interpolation,
            Present = present
        };
    }

    private static JsonException UnknownType() => new("type debe ser uno de: " + string.Join(", ",
        Kinds.Keys.Concat(DistributionFamilies.All.Select(info => info.Literal))));

    private static double Number(ref Utf8JsonReader reader, string name)
    {
        if (reader.TokenType != JsonTokenType.Number) throw new JsonException($"{name} debe ser un número.");
        return reader.GetDouble();
    }

    private static PointDocument[] ReadPoints(ref Utf8JsonReader reader)
    {
        if (reader.TokenType != JsonTokenType.StartArray) throw new JsonException("points debe ser un array.");
        var points = new List<PointDocument>();
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            if (reader.TokenType != JsonTokenType.StartObject) throw new JsonException("Cada punto debe ser un objeto {value, weight}.");
            double? value = null, weight = null;
            while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
            {
                var name = reader.GetString()!;
                reader.Read();
                switch (name)
                {
                    case "value" when value is null: value = Number(ref reader, name); break;
                    case "weight" when weight is null: weight = Number(ref reader, name); break;
                    case "value" or "weight": throw new JsonException($"Propiedad duplicada en un punto: {name}.");
                    default: throw new JsonException($"Propiedad desconocida en un punto: {name}.");
                }
            }
            if (value is null || weight is null) throw new JsonException("Cada punto necesita value y weight.");
            points.Add(new PointDocument(value.Value, weight.Value));
        }
        return points.ToArray();
    }

    public override void Write(Utf8JsonWriter writer, DistributionDocument document, JsonSerializerOptions options)
    {
        if (document.Type is not { } type) throw new JsonException("Una distribución escrita necesita un tipo.");
        writer.WriteStartObject();
        if (type == DistributionKind.Expression)
        {
            writer.WriteString("kind", Literal(document));
            writer.WriteString("text", document.Text);
            writer.WriteEndObject();
            return;
        }
        writer.WriteString("type", Literal(document));
        foreach (var (name, value) in document.Numbers) writer.WriteNumber(name, value);
        if (document.Points is { } points)
        {
            writer.WriteStartArray("points");
            foreach (var point in points)
            {
                writer.WriteStartObject();
                writer.WriteNumber("value", point.Value);
                writer.WriteNumber("weight", point.Weight);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
        }
        if (document.Interpolation is { } interpolation) writer.WriteString("interpolation", interpolation);
        writer.WriteEndObject();
    }
}
