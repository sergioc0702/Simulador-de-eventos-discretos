using Simulador.Model;

namespace Simulador.Application;

/// <summary>
/// <see cref="WarmUp"/> seconds are run but not measured; <see cref="Replications"/> independent runs
/// use seeds Seed, Seed + 1, … With one replication and no warm-up the run is the usual one.
/// </summary>
public sealed record RunSettings(double Horizon = 3600, int Seed = 42,
    int MaxEventsAtSameTime = 1_000_000, int MaxTransfersAtSameTime = 1_000_000)
{
    public const int MaxReplications = 1000;
    public DurationUnit TimeUnit { get; init; }
    public bool ClockAsDuration { get; init; }
    public double WarmUp { get; init; }
    public ProjectCalendar? Calendar { get; init; }
    public int Replications { get; init; } = 1;

    public void Validate()
    {
        if (!Enum.IsDefined(TimeUnit)) throw new ArgumentOutOfRangeException(nameof(TimeUnit));
        if (!double.IsFinite(Horizon) || Horizon < 0) throw new ArgumentOutOfRangeException(nameof(Horizon));
        if (!double.IsFinite(WarmUp) || WarmUp < 0 || (WarmUp > 0 && WarmUp >= Horizon))
            throw new ArgumentOutOfRangeException(nameof(WarmUp), WarmUp, "The warm-up must be finite, nonnegative and shorter than the horizon.");
        if (Replications is < 1 or > MaxReplications)
            throw new ArgumentOutOfRangeException(nameof(Replications), Replications, $"Use between 1 and {MaxReplications} replications.");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxEventsAtSameTime);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxTransfersAtSameTime);
        Calendar?.Validate(Horizon);
    }
}

public sealed record SimulationProject(string Name, NetworkDefinition Network, RunSettings Run, ProjectLayout? Layout = null)
{
    public DashboardSettings Dashboard { get; init; } = DashboardSettings.Empty;
    public PlantPlan? Plan { get; init; }

    private readonly IReadOnlyList<ModelParameter> _parameters = Array.Empty<ModelParameter>();
    private readonly IReadOnlyList<ModelScenario> _variants = Array.Empty<ModelScenario>();
    private readonly IReadOnlyList<ProjectMeasure> _measures = Array.Empty<ProjectMeasure>();

    private readonly IReadOnlyList<ProcessFlowDefinition> _processFlows = [];
    public IReadOnlyList<ProcessFlowDefinition> ProcessFlows
    {
        get => _processFlows;
        init => _processFlows = Array.AsReadOnly(value.ToArray());
    }

    public IReadOnlyList<ModelParameter> Parameters
    {
        get => _parameters;
        init => _parameters = Array.AsReadOnly(value.ToArray());
    }

    public IReadOnlyList<ModelScenario> Variants
    {
        get => _variants;
        init => _variants = Array.AsReadOnly(value.ToArray());
    }

    /// <summary>The user's measures, computed in each replication (at most <see cref="ProjectMeasure.MaxCount"/>).</summary>
    public IReadOnlyList<ProjectMeasure> Measures
    {
        get => _measures;
        init => _measures = Array.AsReadOnly(value.ToArray());
    }

    private readonly IReadOnlyList<Execution.SavedExperiment> _experiments = Array.Empty<Execution.SavedExperiment>();

    public IReadOnlyList<Execution.SavedExperiment> Experiments
    {
        get => _experiments;
        init
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var copy = value.ToArray();
            foreach (var experiment in copy)
            {
                ArgumentNullException.ThrowIfNull(experiment);
                if (!names.Add(experiment.Name))
                    throw new ArgumentException($"Ya existe un experimento llamado «{experiment.Name}».");
            }
            _experiments = Array.AsReadOnly(copy);
        }
    }

    public double GetParameterValue(string name)
    {
        return FindParameter(name).Read(Network);
    }

    internal ModelParameter FindParameter(string name) => Parameters.FirstOrDefault(parameter =>
        string.Equals(parameter.Name, name, StringComparison.OrdinalIgnoreCase))
        ?? throw new ArgumentException($"No se encontró el parámetro «{name}».");

    public void Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(Name);
        ArgumentNullException.ThrowIfNull(Network);
        ArgumentNullException.ThrowIfNull(Run);
        Run.Validate();
        Network.Validate();
        Dashboard.Validate(this);
        Run.Calendar?.ValidateMachines(Network);
        ProcessFlowDefinition.Validate(ProcessFlows, Network);
        Layout?.Validate(Network.Nodes.Select(node => node.Id));
        ValidateParameters();
        Execution.MeasureSet.Validate(this);
        if (Variants.Count == 0) return;
        var variantNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var variant in Variants)
        {
            ArgumentNullException.ThrowIfNull(variant);
            if (!variantNames.Add(variant.Name))
                throw new ArgumentException($"Ya existe una variante llamada «{variant.Name}».");
            variant.ValidateValues(this);
        }
    }

    private void ValidateParameters()
    {
        if (Parameters.Count == 0) return;

        var nodes = Network.Nodes.ToDictionary(node => node.Id, StringComparer.Ordinal);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var targets = new HashSet<(string, ModelParameterField)>();
        foreach (var parameter in Parameters)
        {
            ArgumentNullException.ThrowIfNull(parameter);
            parameter.ValidateName();
            if (!names.Add(parameter.Name))
                throw new ArgumentException($"Ya existe un parámetro llamado «{parameter.Name}».");
            if (parameter.NodeId is null) throw new ArgumentException($"No se encontró el elemento del parámetro «{parameter.Name}».");
            if (parameter.IsFree && !string.Equals(parameter.Name, parameter.NodeId, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException($"El valor libre «{parameter.Name}» debe llamarse igual que su parámetro.");
            if (!targets.Add((parameter.IsFree ? parameter.NodeId.ToLowerInvariant() : parameter.NodeId, parameter.Field)))
                throw new ArgumentException($"«{parameter.NodeId}» tiene más de un parámetro para la misma propiedad.");
            if (!parameter.IsFree && !nodes.ContainsKey(parameter.NodeId))
                throw new ArgumentException($"No se encontró el elemento del parámetro «{parameter.Name}».");
            _ = parameter.Read(Network);
        }
    }
}
