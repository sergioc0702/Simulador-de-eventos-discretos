using System.Text.Json;
using System.Text.Json.Serialization;

namespace Simulador.Infrastructure.Projects;

internal enum DistributionKind { Constant, Uniform, Exponential, Triangular, Normal, Empirical, Expression }

/// <summary>
/// Wire form of a duration. Version 1–2 files store a bare number (<see cref="IsBareNumber"/>);
/// version 3 stores an object with a type literal and its parameters. The mapper checks which
/// form the file's version allows and which parameters each type needs.
/// </summary>
[JsonConverter(typeof(DistributionDocumentConverter))]
internal sealed class DistributionDocument
{
    public bool IsBareNumber { get; init; }
    public DistributionKind? Type { get; init; }
    public double? Value { get; init; }
    public string? Text { get; init; }
    public double? Min { get; init; }
    public double? Max { get; init; }
    public double? Mode { get; init; }
    public double? Mean { get; init; }
    public double? StdDev { get; init; }
    public PointDocument[]? Points { get; init; }

    /// <summary>Names of the parameters present, in wire spelling, for exact per-type checks.</summary>
    public IReadOnlySet<string> Present { get; init; } = new HashSet<string>();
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

    internal static string Literal(DistributionKind kind) =>
        kind == DistributionKind.Expression ? "expression" : Kinds.First(pair => pair.Value == kind).Key;

    public override DistributionDocument Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return new DistributionDocument { IsBareNumber = true, Value = reader.GetDouble() };
        if (reader.TokenType != JsonTokenType.StartObject)
            throw new JsonException("Se esperaba un número o un objeto de distribución.");

        var present = new HashSet<string>(StringComparer.Ordinal);
        DistributionKind? type = null;
        double? value = null, min = null, max = null, mode = null, mean = null, stdDev = null;
        PointDocument[]? points = null;
        string? text = null;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var name = reader.GetString()!;
            if (!present.Add(name)) throw new JsonException($"Propiedad duplicada en la distribución: {name}.");
            reader.Read();
            switch (name)
            {
                case "type":
                    if (reader.TokenType != JsonTokenType.String || !Kinds.TryGetValue(reader.GetString()!, out var kind))
                        throw new JsonException("type debe ser uno de: " + string.Join(", ", Kinds.Keys));
                    type = kind;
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
                case "value": value = Number(ref reader, name); break;
                case "min": min = Number(ref reader, name); break;
                case "max": max = Number(ref reader, name); break;
                case "mode": mode = Number(ref reader, name); break;
                case "mean": mean = Number(ref reader, name); break;
                case "stdDev": stdDev = Number(ref reader, name); break;
                case "points": points = ReadPoints(ref reader); break;
                default: throw new JsonException($"Propiedad desconocida en la distribución: {name}.");
            }
        }
        if (present.Contains("kind") && present.Contains("type"))
            throw new JsonException("Usa solo kind o type para indicar la distribución.");
        present.Remove("type");
        present.Remove("kind");
        return new DistributionDocument
        {
            Type = type, Value = value, Min = min, Max = max, Mode = mode, Mean = mean, StdDev = stdDev,
            Points = points, Text = text, Present = present
        };
    }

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
            writer.WriteString("kind", Literal(type));
            writer.WriteString("text", document.Text);
            writer.WriteEndObject();
            return;
        }
        writer.WriteString("type", Literal(type));
        if (document.Value is { } value) writer.WriteNumber("value", value);
        if (document.Min is { } min) writer.WriteNumber("min", min);
        if (document.Mode is { } mode) writer.WriteNumber("mode", mode);
        if (document.Max is { } max) writer.WriteNumber("max", max);
        if (document.Mean is { } mean) writer.WriteNumber("mean", mean);
        if (document.StdDev is { } stdDev) writer.WriteNumber("stdDev", stdDev);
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
        writer.WriteEndObject();
    }
}
