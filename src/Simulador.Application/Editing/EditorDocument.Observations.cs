using Simulador.Application.Execution;
using Simulador.Model;
using Simulador.Model.Expressions;

namespace Simulador.Application.Editing;

public sealed partial class EditorDocument
{
    /// <summary>Replaces the milestones as one undoable step.</summary>
    public void SetMilestones(IReadOnlyList<MilestoneDefinition> milestones)
    {
        ArgumentNullException.ThrowIfNull(milestones);
        Current.Network.ValidateMilestones(milestones);
        var before = Current.Network.Milestones;
        if (before.SequenceEqual(milestones)) return;
        var removed = before.Where(milestone => !milestones.Any(kept =>
            string.Equals(kept.Name, milestone.Name, StringComparison.OrdinalIgnoreCase))).Select(milestone => milestone.Name).ToArray();
        RequireMilestonesUnused(removed);
        Current = _history.Execute(Current, new MilestonesChange([.. before], [.. milestones]));
    }

    /// <summary>Replaces the project measures as one undoable step; each is checked against the model.</summary>
    public void SetMeasures(IReadOnlyList<ProjectMeasure> measures)
    {
        ArgumentNullException.ThrowIfNull(measures);
        MeasureSet.Validate(Current with { Measures = measures });
        if (Current.Measures.SequenceEqual(measures)) return;
        Current = _history.Execute(Current, new MeasuresChange([.. Current.Measures], [.. measures]));
    }

    /// <summary>Milestones that a project measure reads with <c>hito(nombre)</c> cannot be removed or renamed.</summary>
    private void RequireMilestonesUnused(IReadOnlyList<string> names)
    {
        if (names.Count == 0) return;
        foreach (var measure in Current.Measures)
        {
            Expression expression;
            try { expression = ExpressionParser.Parse(measure.Expression); }
            catch (FormatException) { continue; }
            var used = Calls(expression).FirstOrDefault(call => call.Name == "hito" &&
                names.Contains(((ReferenceExpression)call.Arguments[0]).Name, StringComparer.OrdinalIgnoreCase));
            if (used is not null)
                throw new ArgumentException($"El hito «{((ReferenceExpression)used.Arguments[0]).Name}» se usa en la medida «{measure.Name}». Cámbiala antes de quitar o renombrar el hito.");
        }
    }

    private static IEnumerable<CallExpression> Calls(Expression expression)
    {
        switch (expression)
        {
            case CallExpression call:
                yield return call;
                foreach (var inner in call.Arguments.SelectMany(Calls)) yield return inner;
                break;
            case TableExpression table:
                foreach (var inner in Calls(table.Row).Concat(Calls(table.Column))) yield return inner;
                break;
            case UnaryExpression unary:
                foreach (var inner in Calls(unary.Operand)) yield return inner;
                break;
            case BinaryExpression binary:
                foreach (var inner in Calls(binary.Left).Concat(Calls(binary.Right))) yield return inner;
                break;
        }
    }
}

internal sealed record MilestonesChange(MilestoneDefinition[] Before, MilestoneDefinition[] After, EditorChange? Inner = null) : EditorChange
{
    public override SimulationProject Apply(SimulationProject project, bool forward)
    {
        var applied = Inner?.Apply(project, forward) ?? project;
        return applied with { Network = applied.Network.WithMilestones(forward ? After : Before) };
    }
}

internal sealed record MeasuresChange(ProjectMeasure[] Before, ProjectMeasure[] After) : EditorChange
{
    public override SimulationProject Apply(SimulationProject project, bool forward) =>
        project with { Measures = forward ? After : Before };
}
