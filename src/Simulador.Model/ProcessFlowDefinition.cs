namespace Simulador.Model;

public abstract record ProcessActivity;
public sealed record TakeResource(string ResourceId, int Units) : ProcessActivity;
public sealed record ReturnResource(string ResourceId) : ProcessActivity;
public sealed record ProcessDelay(double Seconds) : ProcessActivity;
public sealed record CallProcess(string FlowName) : ProcessActivity;

public sealed class ProcessFlowDefinition(string name, double? startAt, IEnumerable<ProcessActivity> activities)
{
    public string Name { get; } = name;
    public double? StartAt { get; } = startAt;
    public IReadOnlyList<ProcessActivity> Activities { get; } = Array.AsReadOnly(activities.ToArray());

    // Each resource has two possible states at entry. -1 means that path releases an
    // unheld resource or takes an already held resource. Subflow summaries compose in order.
    private readonly record struct Ownership(int FromFree, int FromHeld)
    {
        internal int Apply(int state) => state switch { 0 => FromFree, 1 => FromHeld, _ => -1 };
        internal Ownership Then(Ownership next) => new(next.Apply(FromFree), next.Apply(FromHeld));
    }

    public static void Validate(IReadOnlyList<ProcessFlowDefinition> flows, NetworkDefinition network)
    {
        if (flows.Count == 0) return;
        var byName = new Dictionary<string, ProcessFlowDefinition>(StringComparer.Ordinal);
        var resources = network.Nodes.OfType<ResourceNodeDefinition>().ToDictionary(n => n.Id, n => n.Resource.Count);
        foreach (var flow in flows)
        {
            if (flow is null || string.IsNullOrWhiteSpace(flow.Name) || !byName.TryAdd(flow.Name, flow))
                throw new ArgumentException("Escribe un nombre distinto para cada flujo.");
            if (flow.StartAt is { } time && (!double.IsFinite(time) || time < 0))
                throw new ArgumentException($"«{flow.Name}»: escribe un inicio finito de cero o más segundos.");
        }
        var callers = flows.ToDictionary(flow => flow, _ => new List<ProcessFlowDefinition>());
        var pending = new Dictionary<ProcessFlowDefinition, int>();
        foreach (var flow in flows)
        {
            var calls = flow.Activities.OfType<CallProcess>().Select(call => call.FlowName).Distinct().ToArray();
            pending[flow] = calls.Length;
            foreach (var name in calls)
            {
                if (name is null || !byName.TryGetValue(name, out var target) || target.StartAt is not null)
                    throw new ArgumentException($"«{flow.Name}»: selecciona un subflujo existente para la llamada «{name}».");
                callers[target].Add(flow);
            }
        }
        var ready = new Queue<ProcessFlowDefinition>(flows.Where(flow => pending[flow] == 0));
        var summaries = new Dictionary<string, Dictionary<string, Ownership>>();
        while (ready.TryDequeue(out var flow))
        {
            var effects = new Dictionary<string, Ownership>();
            void Append(string id, Ownership next)
            {
                var combined = effects.GetValueOrDefault(id, new(0, 1)).Then(next);
                if (combined == new Ownership(-1, -1))
                    throw new ArgumentException($"«{flow.Name}»: alterna la toma y devolución del recurso «{id}».");
                effects[id] = combined;
            }
            foreach (var activity in flow.Activities)
            {
                switch (activity)
                {
                    case TakeResource take when take.ResourceId is not null && resources.TryGetValue(take.ResourceId, out var size)
                        && take.Units > 0 && take.Units <= size:
                        Append(take.ResourceId, new(1, -1));
                        break;
                    case ReturnResource give when give.ResourceId is not null && resources.ContainsKey(give.ResourceId):
                        Append(give.ResourceId, new(-1, 0));
                        break;
                    case ProcessDelay delay when double.IsFinite(delay.Seconds) && delay.Seconds >= 0:
                        break;
                    case CallProcess call:
                        foreach (var (id, effect) in summaries[call.FlowName]) Append(id, effect);
                        break;
                    default:
                        throw new ArgumentException($"«{flow.Name}»: revisa el recurso, sus unidades o la duración de la actividad.");
                }
            }
            if (flow.StartAt.HasValue && effects.Any(effect => effect.Value.FromFree != 0))
                throw new ArgumentException($"«{flow.Name}»: cada ficha debe tomar sus recursos antes de devolverlos y terminar sin reservas.");
            summaries.Add(flow.Name, effects);
            foreach (var caller in callers[flow])
                if (--pending[caller] == 0) ready.Enqueue(caller);
        }
        if (summaries.Count != flows.Count)
            throw new ArgumentException("Hay llamadas circulares. Quita una llamada para terminar el subflujo.");
    }
}
