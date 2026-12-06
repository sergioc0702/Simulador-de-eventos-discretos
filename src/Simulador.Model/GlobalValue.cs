using Simulador.Model.Expressions;

namespace Simulador.Model;

/// <summary>A named number of the model that expressions read as <c>parametro.nombre</c>; it does not change during a run.</summary>
public sealed record GlobalValue(string Name, double Value)
{
    public const int MaxCount = 100;

    /// <summary>A letter, then letters, digits or '_'; not a word of the expression language.</summary>
    public static void ValidateName(string? name)
    {
        if (!AttributeAssignment.IsName(name) || ExpressionParser.IsReserved(name!))
            throw new ArgumentException($"«{name}» no sirve como nombre de valor libre: empieza por una letra, usa letras, números o '_' y evita las palabras del lenguaje.");
    }

    internal static IReadOnlySet<string> Validate(IReadOnlyList<GlobalValue> globals)
    {
        if (globals.Count > MaxCount) throw new ArgumentException($"Un modelo tiene como máximo {MaxCount} valores libres.");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var global in globals)
        {
            if (global is null) throw new ArgumentException("Los valores libres no pueden ser nulos.");
            ValidateName(global.Name);
            if (!double.IsFinite(global.Value)) throw new ArgumentException($"Escribe un número finito para «{global.Name}».");
            if (!names.Add(global.Name)) throw new ArgumentException($"Ya existe un valor libre llamado «{global.Name}».");
        }
        return names;
    }
}
