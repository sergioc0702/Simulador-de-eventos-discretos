using System.Globalization;
using Simulador.Application.Analysis;

namespace Simulador.Desktop.ViewModels;

/// <summary>One fitted family as the table shows it, with its figures already written in Spanish.</summary>
public sealed class FitRow
{
    internal const string ContinuousGroup = "Continuas";
    internal const string DiscreteGroup = "Discretas (solo valores enteros)";
    private const string Missing = "—";
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");

    /// <param name="bestAic">The smallest AIC of the row's group, for <see cref="Delta"/>.</param>
    /// <param name="shape">What the family expects in each bar, or null without an estimate.</param>
    internal FitRow(FitCandidate candidate, double bestAic, FitShape? shape)
    {
        Candidate = candidate;
        Shape = shape;
        var estimated = candidate.Exact is not null;
        Group = FitFamilies.IsDiscrete(candidate.Family) ? DiscreteGroup : ContinuousGroup;
        Parameters = estimated ? Describe(candidate.Family, candidate.Parameters) : "";
        Aic = estimated ? candidate.Aic.ToString("N1", Spanish) : Missing;
        Delta = estimated ? (candidate.Aic - bestAic).ToString("N1", Spanish) : Missing;
        KolmogorovSmirnov = estimated ? candidate.KolmogorovSmirnov.ToString("F3", Spanish) : Missing;
        AndersonDarling = !estimated || double.IsNaN(candidate.AndersonDarling) ? Missing
            : double.IsPositiveInfinity(candidate.AndersonDarling) ? "∞"
            : candidate.AndersonDarling.ToString("F3", Spanish);
        Verdict = candidate.Verdict switch
        {
            FitVerdict.NoEvidenceAgainst => "Sin evidencia en contra",
            FitVerdict.Rejected => "Supera el umbral",
            FitVerdict.NotEstimated => "No se pudo estimar",
            _ => "No aplica"
        };
    }

    public FitCandidate Candidate { get; }
    public string Group { get; }
    public string Family => Candidate.Label;

    /// <summary>Like «escala 2,0213 s · forma 2,9871»; empty without an estimate.</summary>
    public string Parameters { get; }

    public string Aic { get; }

    /// <summary>AIC minus the smallest of the group: 0 is the best, and below 2 the data hardly tell them apart.</summary>
    public string Delta { get; }

    public string KolmogorovSmirnov { get; }

    /// <summary>A², «∞» when a value falls where the family gives probability 0 or 1, «—» for a discrete family.</summary>
    public string AndersonDarling { get; }

    public string Verdict { get; }
    public FitVerdict VerdictKind => Candidate.Verdict;
    public string Note => Candidate.Note;

    /// <summary>The rounded estimate is a valid time, so it can go to the editor.</summary>
    public bool CanUse => Candidate.ForUse is not null;

    public FitShape? Shape { get; }

    private static string Describe(FitFamily family, IReadOnlyList<double> values)
    {
        (string Name, string Unit)[] names = family switch
        {
            FitFamily.Exponential => [("media", " s")],
            FitFamily.Normal => [("media", " s"), ("desviación", " s")],
            FitFamily.Uniform => [("mínimo", " s"), ("máximo", " s")],
            FitFamily.Logistic or FitFamily.Laplace or FitFamily.ExtremeValueMax or FitFamily.ExtremeValueMin =>
                [("ubicación", " s"), ("escala", " s")],
            FitFamily.Poisson => [("media", "")],
            FitFamily.Geometric => [("probabilidad de éxito", " %")],
            FitFamily.NegativeBinomial => [("éxitos", ""), ("probabilidad de éxito", " %")],
            FitFamily.DiscreteUniform => [("mínimo", ""), ("máximo", "")],
            _ => [("escala", " s"), ("forma", "")]
        };
        return string.Join(" · ", names.Select((name, i) => $"{name.Name} {Number(values[i])}{name.Unit}"));
    }

    private static string Number(double value) =>
        Math.Abs(value) >= 100_000 ? value.ToString("N0", Spanish) : value.ToString("G5", Spanish);
}
