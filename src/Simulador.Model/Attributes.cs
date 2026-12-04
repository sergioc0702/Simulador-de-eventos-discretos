namespace Simulador.Model;

/// <summary>
/// A name, colour and priority for an entity type. The colour (#RRGGBB) is only for drawing; the
/// priority, when set, replaces the source's for entities of this type, also those made by assembling
/// or splitting.
/// </summary>
public sealed record EntityTypeDefinition(int Type, string Name)
{
    public const int MaxName = 40;
    public string? Color { get; init; }
    public int? Priority { get; init; }

    internal void Validate()
    {
        TypedList.ValidType(Type, nameof(Type));
        if (string.IsNullOrWhiteSpace(Name) || Name.Trim().Length != Name.Length || Name.Length > MaxName)
            throw new ArgumentException($"Type names are 1 to {MaxName} characters, without leading or trailing spaces.", nameof(Name));
        if (Color is not null && !IsColor(Color))
            throw new ArgumentException("Type colours are written #RRGGBB.", nameof(Color));
    }

    public static bool IsColor(string text) =>
        text.Length == 7 && text[0] == '#' && text.AsSpan(1).IndexOfAnyExcept("0123456789abcdefABCDEF") < 0;
}

public enum Comparison { Less, LessOrEqual, Greater, GreaterOrEqual, Equal, NotEqual }

/// <summary>Whether an entity's attribute compares as stated with <paramref name="Value"/>.</summary>
public sealed record AttributeCondition(string Attribute, Comparison Comparison, double Value)
{
    public bool Holds(double attribute) => Comparison switch
    {
        Comparison.Less => attribute < Value,
        Comparison.LessOrEqual => attribute <= Value,
        Comparison.Greater => attribute > Value,
        Comparison.GreaterOrEqual => attribute >= Value,
        Comparison.Equal => attribute == Value,
        Comparison.NotEqual => attribute != Value,
        _ => throw new ArgumentOutOfRangeException(nameof(Comparison))
    };

    internal void Validate()
    {
        AttributeAssignment.ValidName(Attribute);
        if (!Enum.IsDefined(Comparison)) throw new ArgumentOutOfRangeException(nameof(Comparison));
        if (!double.IsFinite(Value)) throw new ArgumentOutOfRangeException(nameof(Value), Value, "A condition compares with a finite value.");
    }
}

/// <summary>
/// A numeric attribute a source gives each entity it creates, drawn from <paramref name="Value"/>;
/// with <see cref="Type"/>, only entities of that type get it. Attributes do not change afterwards and
/// an attribute an entity did not get reads as 0.
/// </summary>
public sealed record AttributeAssignment(string Name, Distribution Value)
{
    public const int MaxName = 40;
    public int? Type { get; init; }

    internal void Validate()
    {
        ValidName(Name);
        ArgumentNullException.ThrowIfNull(Value, nameof(Value));
        Value.Validate(nameof(Value));
        if (Type is { } type) TypedList.ValidType(type, nameof(Type));
    }

    /// <summary>A letter, then letters, digits or underscores, up to <see cref="MaxName"/> characters.</summary>
    public static bool IsName(string? name) =>
        !string.IsNullOrEmpty(name) && name.Length <= MaxName && char.IsLetter(name[0])
        && name.All(character => char.IsLetterOrDigit(character) || character == '_');

    internal static void ValidName(string? name)
    {
        if (!IsName(name))
            throw new ArgumentException($"Attribute names start with a letter and use letters, digits or '_', up to {MaxName} characters: '{name}'.");
    }
}
