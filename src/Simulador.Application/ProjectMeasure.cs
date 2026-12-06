namespace Simulador.Application;

/// <summary>Whether more or less of a measure is better; the optimizer and the scenarios use it.</summary>
public enum MeasureGoal { None, Maximize, Minimize }

/// <summary>
/// A number the user defines with an expression, computed in each replication from what was measured
/// after the warm-up (see <see cref="Execution.MeasureSet"/> for the language).
/// </summary>
public sealed record ProjectMeasure(string Name, string Expression, MeasureGoal Goal = MeasureGoal.None)
{
    public const int MaxCount = 20;

    /// <summary>The plant indicators a measure reads by bare name.</summary>
    public static IReadOnlyList<string> Indicators { get; } =
        ["salidas_hora", "terminadas", "en_sistema", "espera_media", "permanencia_media", "tiempo"];

    public bool? HigherIsBetter => Goal switch
    {
        MeasureGoal.Maximize => true,
        MeasureGoal.Minimize => false,
        _ => null
    };
}
