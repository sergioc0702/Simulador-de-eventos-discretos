using System.Collections.ObjectModel;
using System.Globalization;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Model;

namespace Simulador.Desktop.ViewModels;

internal sealed class ProcessCanvasDraft(SimulationProject project)
{
    public ObservableCollection<ProcessFlowDraft> Flows { get; } = new(project.ProcessFlows.Select(flow => new ProcessFlowDraft(flow)));
    public string[] Resources { get; } = project.Network.Nodes.OfType<ResourceNodeDefinition>().Select(n => n.Id).ToArray();

    public ProcessFlowDraft AddFlow()
    {
        var index = 1;
        while (Flows.Any(flow => flow.Name == $"Flujo {index}")) index++;
        var next = new ProcessFlowDraft(new($"Flujo {index}", 0, []));
        Flows.Add(next);
        return next;
    }

    public ProcessFlowDefinition[] Build() => Flows.Select(flow => flow.Build()).ToArray();
}

internal sealed class ProcessFlowDraft(ProcessFlowDefinition flow) : ObservableObject
{
    private string _name = flow.Name;
    public string Name { get => _name; set => Set(ref _name, value); }
    public string StartAt { get; set; } = flow.StartAt?.ToString("R", CultureInfo.InvariantCulture) ?? "";
    public ObservableCollection<ProcessCardDraft> Cards { get; } = new(flow.Activities.Select(activity => new ProcessCardDraft(activity)));

    public ProcessCardDraft Add(ProcessActivity activity)
    {
        var card = new ProcessCardDraft(activity);
        Cards.Add(card);
        return card;
    }

    public ProcessFlowDefinition Build() => new(Name.Trim(), string.IsNullOrWhiteSpace(StartAt) ? null : EditorNumber.Duration(StartAt, "Inicio"),
        Cards.Select(card => card.Build()));
}

internal sealed class ProcessCardDraft(ProcessActivity activity)
{
    public string Title => activity switch { TakeResource => "Tomar", ReturnResource => "Devolver", ProcessDelay => "Esperar", _ => "Llamar" };
    public bool UsesResource => activity is TakeResource or ReturnResource;
    public bool IsCall => activity is CallProcess;
    public bool HasValue => activity is TakeResource or ProcessDelay;
    public bool IsDelay => activity is ProcessDelay;
    public string ValueLabel => activity is TakeResource ? "Unidades" : "Duración";
    public string Target { get; set; } = activity switch
    {
        TakeResource take => take.ResourceId, ReturnResource give => give.ResourceId, CallProcess call => call.FlowName, _ => ""
    };
    public string Value { get; set; } = activity switch
    {
        TakeResource take => take.Units.ToString(CultureInfo.InvariantCulture),
        ProcessDelay delay => delay.Seconds.ToString("R", CultureInfo.InvariantCulture), _ => ""
    };
    public ProcessActivity Build() => activity switch
    {
        TakeResource => new TakeResource(Target, EditorNumber.Int(Value, "Unidades")),
        ReturnResource => new ReturnResource(Target),
        CallProcess => new CallProcess(Target),
        _ => new ProcessDelay(EditorNumber.Duration(Value, "Duración"))
    };
}
