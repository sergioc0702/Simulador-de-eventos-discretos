using Simulador.Application;
using Simulador.Model;

namespace Simulador.Infrastructure.Projects;

internal sealed record ProcessFlowDocument(string Name, ProcessActivityDocument[] Activities, double? StartAt = null);
internal sealed record ProcessActivityDocument(string Kind, string? Target = null, int? Units = null, double? Seconds = null);

internal static partial class ProjectDocumentMapper
{
    private const int ProcessFlowVersion = 16;

    private static ProcessFlowDocument WriteProcessFlow(ProcessFlowDefinition flow) =>
        new(flow.Name, flow.Activities.Select<ProcessActivity, ProcessActivityDocument>(activity => activity switch
        {
            TakeResource take => new("acquire", take.ResourceId, take.Units),
            ReturnResource give => new("release", give.ResourceId),
            ProcessDelay delay => new("delay", Seconds: delay.Seconds),
            CallProcess call => new("call", call.FlowName),
            _ => throw new ArgumentException("Actividad de ficha desconocida.")
        }).ToArray(), flow.StartAt);

    private static ProcessFlowDefinition ReadProcessFlow(ProcessFlowDocument? flow, int index)
    {
        var path = $"$.processFlows[{index}]";
        if (flow is null) throw new ProjectFormatException("Se esperaba un flujo de fichas.", ProjectFormatError.InvalidProject, path);
        return new(flow.Name, flow.StartAt, flow.Activities.Select<ProcessActivityDocument, ProcessActivity>((activity, i) => activity switch
        {
            { Kind: "acquire", Target: { } id, Units: { } units, Seconds: null } => new TakeResource(id, units),
            { Kind: "release", Target: { } id, Units: null, Seconds: null } => new ReturnResource(id),
            { Kind: "delay", Target: null, Units: null, Seconds: { } seconds } => new ProcessDelay(seconds),
            { Kind: "call", Target: { } name, Units: null, Seconds: null } => new CallProcess(name),
            _ => throw new ProjectFormatException("Revisa el tipo y las propiedades de la actividad de ficha.",
                ProjectFormatError.InvalidProject, $"{path}.activities[{i}]")
        }));
    }
}
