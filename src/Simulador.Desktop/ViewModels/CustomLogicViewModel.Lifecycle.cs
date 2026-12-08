using System.Collections.Immutable;
using System.Globalization;
using Simulador.Application.Editing;
using Simulador.Model;
using Simulador.Model.Expressions;

namespace Simulador.Desktop.ViewModels;

public sealed class LifecycleRuleDraft(TriggerMoment moment, string text, Action changed) : ObservableObject
{
    private string _text = text;
    public TriggerMoment Moment { get; } = moment;
    public string Label => LifecycleRule.Label(Moment);
    public string Text
    {
        get => _text;
        set
        {
            if (!Set(ref _text, value)) return;
            Raise(nameof(Error));
            changed();
        }
    }
    public string Error
    {
        get
        {
            try
            {
                foreach (var statement in Statements) LifecycleStatement.Parse(statement);
                return "";
            }
            catch (Exception error) when (error is ArgumentException or ExpressionException) { return error.Message; }
        }
    }

    internal ImmutableArray<string> Statements => [.. Text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
}

public sealed partial class CustomLogicViewModel
{
    private string _timerFirst = "", _timerRepeat = "", _receiveInto = "";
    public IReadOnlyList<LifecycleRuleDraft> LifecycleRules { get; private set; } = [];
    public string TimerFirst { get => _timerFirst; set { if (Set(ref _timerFirst, value)) _changed(); } }
    public string TimerRepeat { get => _timerRepeat; set { if (Set(ref _timerRepeat, value)) _changed(); } }
    public string ReceiveInto { get => _receiveInto; set { if (Set(ref _receiveInto, value)) _changed(); } }

    private void LoadLifecycle(FlowNodeDefinition? node)
    {
        var triggers = node?.Triggers;
        TimerFirst = triggers?.Timer?.First.ToString("G", CultureInfo.InvariantCulture) ?? "";
        TimerRepeat = triggers?.Timer?.Repeat?.ToString("G", CultureInfo.InvariantCulture) ?? "";
        ReceiveInto = triggers?.ReceiveInto ?? "";
        LifecycleRules = node is null ? [] : Enum.GetValues<TriggerMoment>().Where(moment => LifecycleRule.Supports(moment, node))
            .Select(moment => new LifecycleRuleDraft(moment,
                triggers?.Lifecycle.FirstOrDefault(rule => rule.Moment == moment) is { } rule
                    ? string.Join(Environment.NewLine, rule.Statements) : "", _changed)).ToArray();
        Raise(nameof(LifecycleRules));
    }

    private TriggerDefinition WithLifecycle(TriggerDefinition triggers)
    {
        var rules = LifecycleRules.Select(rule => new LifecycleRule(rule.Moment, rule.Statements))
            .Where(rule => !rule.Statements.IsEmpty).ToImmutableArray();
        TriggerTimer? timer = null;
        if (!string.IsNullOrWhiteSpace(TimerFirst) || !string.IsNullOrWhiteSpace(TimerRepeat))
            timer = new TriggerTimer(EditorNumber.Duration(TimerFirst, "Primer vencimiento"),
                string.IsNullOrWhiteSpace(TimerRepeat) ? null : EditorNumber.Duration(TimerRepeat, "Intervalo del temporizador"));
        return triggers with { Lifecycle = rules, Timer = timer, ReceiveInto = string.IsNullOrWhiteSpace(ReceiveInto) ? null : ReceiveInto.Trim() };
    }
}
