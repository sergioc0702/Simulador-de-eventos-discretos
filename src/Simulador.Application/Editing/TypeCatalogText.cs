using System.Collections.ObjectModel;
using System.Globalization;
using Simulador.Model;

namespace Simulador.Application.Editing;

/// <summary>
/// The product types written one per line (or separated by semicolons): «número nombre», then an
/// optional colour (a palette name or #RRGGBB) and «prioridad N», such as «2 Tuerca azul prioridad 1».
/// A palette name is the colour only when a name remains before it, so a type can be called «Verde».
/// Types come back in order of number. Messages are for the editor.
/// </summary>
public static class TypeCatalogText
{
    public const string Label = "Tipos de producto";
    private const string Keyword = "prioridad";
    private const string Example = "por ejemplo 1 Tornillo rojo o 2 Tuerca #1F6FB2 prioridad 1.";

    /// <summary>Colour names the editor knows, dark enough to read on the plan.</summary>
    public static readonly IReadOnlyDictionary<string, string> Palette = new ReadOnlyDictionary<string, string>(
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["rojo"] = "#B03A2E",
            ["naranja"] = "#C8661A",
            ["amarillo"] = "#B8920F",
            ["verde"] = "#2E7D4F",
            ["turquesa"] = "#1B8A8A",
            ["azul"] = "#1F6FB2",
            ["morado"] = "#6E4A9E",
            ["gris"] = "#6B7B88"
        });

    public static EntityTypeDefinition[] Parse(string text)
    {
        var entries = (text ?? "").Split([';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var types = new List<EntityTypeDefinition>(entries.Length);
        foreach (var entry in entries)
        {
            var words = entry.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries).ToList();
            if (!int.TryParse(words[0], NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number < 1)
                throw new ArgumentException($"{Label}: cada línea empieza con su número (1 o más) y el nombre, {Example}");
            words.RemoveAt(0);
            int? priority = null;
            var keyword = words.FindIndex(word => string.Equals(word, Keyword, StringComparison.OrdinalIgnoreCase));
            if (keyword >= 0)
            {
                if (keyword != words.Count - 2 || !int.TryParse(words[^1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value))
                    throw new ArgumentException($"{Label}: en «{entry}» la prioridad es un entero y va al final, por ejemplo prioridad 1.");
                priority = value;
                words.RemoveRange(keyword, 2);
            }
            string? color = null;
            if (words.Count > 0 && words[^1].StartsWith('#'))
            {
                if (!EntityTypeDefinition.IsColor(words[^1]))
                    throw new ArgumentException($"{Label}: «{words[^1]}» no es un color; usa {string.Join(", ", Palette.Keys)} o #RRGGBB.");
                color = words[^1];
                words.RemoveAt(words.Count - 1);
            }
            else if (words.Count > 1 && Palette.TryGetValue(words[^1], out var named))
            {
                color = named;
                words.RemoveAt(words.Count - 1);
            }
            if (words.Count == 0) throw new ArgumentException($"{Label}: en «{entry}» falta el nombre, {Example}");
            var name = string.Join(' ', words);
            if (name.Length > EntityTypeDefinition.MaxName)
                throw new ArgumentException($"{Label}: «{name}» es muy largo; los nombres tienen hasta {EntityTypeDefinition.MaxName} caracteres.");
            if (types.Any(type => type.Type == number)) throw new ArgumentException($"{Label}: el tipo {number} está dos veces.");
            if (types.Any(type => string.Equals(type.Name, name, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException($"{Label}: dos tipos se llaman «{name}»; usa nombres distintos.");
            types.Add(new EntityTypeDefinition(number, name) { Color = color, Priority = priority });
        }
        return [.. types.OrderBy(type => type.Type)];
    }

    public static string Format(IEnumerable<EntityTypeDefinition> types) => string.Join(Environment.NewLine, types.Select(type =>
    {
        var line = string.Create(CultureInfo.InvariantCulture, $"{type.Type} {type.Name}");
        if (type.Color is { } color) line += " " + (ColorName(color) ?? color);
        if (type.Priority is { } priority) line += string.Create(CultureInfo.InvariantCulture, $" {Keyword} {priority}");
        return line;
    }));

    /// <summary>The palette name of <paramref name="color"/>, or null when it is not one of them.</summary>
    public static string? ColorName(string color) =>
        Palette.FirstOrDefault(pair => string.Equals(pair.Value, color, StringComparison.OrdinalIgnoreCase)).Key;
}
