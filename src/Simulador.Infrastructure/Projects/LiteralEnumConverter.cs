using System.Text.Json;
using System.Text.Json.Serialization;

namespace Simulador.Infrastructure.Projects;

/// <summary>Accepts only the versioned wire literals, never numeric or combined enum names.</summary>
internal sealed class LiteralEnumConverter<TEnum>(params (string Token, TEnum Value)[] values) : JsonConverter<TEnum>
    where TEnum : struct, Enum
{
    private readonly Dictionary<string, TEnum> _read = values.ToDictionary(pair => pair.Token, pair => pair.Value, StringComparer.Ordinal);
    private readonly Dictionary<TEnum, string> _write = values.ToDictionary(pair => pair.Value, pair => pair.Token);

    public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String && _read.TryGetValue(reader.GetString()!, out var value)) return value;
        throw new JsonException("Se esperaba uno de estos valores: " + string.Join(", ", _read.Keys));
    }

    public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
    {
        if (!_write.TryGetValue(value, out var token)) throw new JsonException("Valor sin representación en esta versión.");
        writer.WriteStringValue(token);
    }
}
