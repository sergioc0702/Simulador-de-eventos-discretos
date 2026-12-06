using Simulador.Model;

namespace Simulador.Application.Analysis;

public static class CoursePalette
{
    private static readonly string[] Colors =
        ["#1F6FB2", "#A34F24", "#28775A", "#7552A1", "#9B3C62", "#63792B", "#177783", "#8F651F"];

    public static string TypeColor(EntityTypeDefinition? type, int typeId) =>
        type?.Color ?? Colors[(Math.Max(1, typeId) - 1) % Colors.Length];
}
