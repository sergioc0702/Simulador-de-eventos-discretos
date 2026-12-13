using Simulador.Application;
using Simulador.Model;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Simulador.Infrastructure.Projects;

public sealed class JsonProjectCodec
{
    internal static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        MaxDepth = 32,
        Converters =
        {
            new LiteralEnumConverter<DashboardChart>(("value", DashboardChart.Value), ("line", DashboardChart.Line),
                ("bars", DashboardChart.Bars), ("ring", DashboardChart.Ring), ("histogram", DashboardChart.Histogram)),
            new LiteralEnumConverter<FlowProfile>(("people", FlowProfile.People), ("walkway", FlowProfile.Walkway),
                ("water", FlowProfile.Water), ("tank", FlowProfile.Tank), ("pipe", FlowProfile.Pipe), ("valve", FlowProfile.Valve)),
            new LiteralEnumConverter<DurationUnit>(("s", DurationUnit.Seconds), ("min", DurationUnit.Minutes),
                ("h", DurationUnit.Hours), ("d", DurationUnit.Days)),
            new LiteralEnumConverter<ModelParameterField>(("operatorCount", ModelParameterField.OperatorCount),
                ("conveyorSpeed", ModelParameterField.ConveyorSpeed), ("processingTime", ModelParameterField.ProcessingTime),
                ("queueCapacity", ModelParameterField.QueueCapacity), ("machineCapacity", ModelParameterField.MachineCapacity),
                ("transporterCount", ModelParameterField.TransporterCount), ("arrivalMean", ModelParameterField.ArrivalMean),
                ("value", ModelParameterField.Value)),
            new LiteralEnumConverter<MeasureGoal>(("maximize", MeasureGoal.Maximize), ("minimize", MeasureGoal.Minimize)),
            new LiteralEnumConverter<FlowNodeKind>(("source", FlowNodeKind.Source), ("queue", FlowNodeKind.Queue),
                ("processor", FlowNodeKind.Processor), ("sink", FlowNodeKind.Sink), ("operators", FlowNodeKind.Operators),
                ("conveyor", FlowNodeKind.Conveyor), ("transporters", FlowNodeKind.Transporters), ("waypoint", FlowNodeKind.Waypoint), ("storage", FlowNodeKind.Storage),
                ("assign", FlowNodeKind.Assign), ("wait", FlowNodeKind.Wait), ("acquire", FlowNodeKind.Acquire), ("release", FlowNodeKind.Release),
                ("synchronize", FlowNodeKind.Synchronize), ("resource", FlowNodeKind.Resource)),
            new LiteralEnumConverter<ChangeOperation>(("set", ChangeOperation.Set), ("add", ChangeOperation.Add)),
            new LiteralEnumConverter<WaitRule>(("untilBelow", WaitRule.UntilBelow), ("batch", WaitRule.Batch)),
            new LiteralEnumConverter<OperatorMode>(("processing", OperatorMode.Processing), ("setup", OperatorMode.Setup),
                ("setupAndProcessing", OperatorMode.SetupAndProcessing)),
            new LiteralEnumConverter<RoutingRule>(("fixed", RoutingRule.Fixed), ("roundRobin", RoutingRule.RoundRobin),
                ("shortestQueue", RoutingRule.ShortestQueue), ("weighted", RoutingRule.Weighted), ("byType", RoutingRule.ByType),
                ("byAttribute", RoutingRule.ByAttribute), ("firstAvailable", RoutingRule.FirstAvailable),
                ("randomAvailable", RoutingRule.RandomAvailable), ("byExpression", RoutingRule.ByExpression), ("byOutput", RoutingRule.ByOutput)),
            new LiteralEnumConverter<PullRule>(("inputOrder", PullRule.InputOrder), ("longestWaiting", PullRule.LongestWaiting),
                ("highestPriority", PullRule.HighestPriority), ("byExpression", PullRule.ByExpression)),
            new LiteralEnumConverter<Comparison>(("less", Comparison.Less), ("lessOrEqual", Comparison.LessOrEqual),
                ("greater", Comparison.Greater), ("greaterOrEqual", Comparison.GreaterOrEqual), ("equal", Comparison.Equal),
                ("notEqual", Comparison.NotEqual)),
            new LiteralEnumConverter<QueueDiscipline>(("fifo", QueueDiscipline.Fifo), ("priority", QueueDiscipline.Priority),
                ("lifo", QueueDiscipline.Lifo), ("random", QueueDiscipline.Random), ("attribute", QueueDiscipline.Attribute)),
            new LiteralEnumConverter<ResourceDispatch>(("fifo", ResourceDispatch.Fifo), ("priority", ResourceDispatch.Priority),
                ("firstFit", ResourceDispatch.FirstFit)),
            new LiteralEnumConverter<StationRole>(("inspection", StationRole.Inspection), ("sorting", StationRole.Sorting),
                ("robot", StationRole.Robot), ("crane", StationRole.Crane), ("elevator", StationRole.Elevator)),
            new LiteralEnumConverter<SetupMode>(("typeChange", SetupMode.OnTypeChange), ("always", SetupMode.Always)),
            new LiteralEnumConverter<ShiftEnd>(("finish", ShiftEnd.Finish), ("pause", ShiftEnd.Pause))
        }
    };

    /// <summary>Writes UTF-8 to a caller-owned stream. Does not close or flush that stream.</summary>
    public async Task WriteAsync(Stream stream, SimulationProject project, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(project);
        cancellationToken.ThrowIfCancellationRequested();
        project.Validate();
        var document = ProjectDocumentMapper.ToDocument(project, cancellationToken);
        await JsonSerializer.SerializeAsync(stream, document, Options, cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
    }

    /// <summary>Reads strict JSON from a caller-owned stream and returns a complete validated project.</summary>
    public async Task<SimulationProject> ReadAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        cancellationToken.ThrowIfCancellationRequested();
        if (!stream.CanRead) throw new ArgumentException("Expected a readable stream.", nameof(stream));
        try
        {
            var document = await JsonSerializer.DeserializeAsync<ProjectDocument>(stream, Options, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            if (document is null)
                throw new ProjectFormatException("Se esperaba un objeto de proyecto JSON.", ProjectFormatError.InvalidJson, "$");
            var project = ProjectDocumentMapper.FromDocument(document, cancellationToken);
            project.Validate();
            cancellationToken.ThrowIfCancellationRequested();
            return project;
        }
        catch (JsonException error)
        {
            throw new ProjectFormatException($"JSON de proyecto inválido en {error.Path ?? "$"}: {error.Message}",
                ProjectFormatError.InvalidJson, error.Path, error);
        }
        catch (ArgumentException error)
        {
            throw new ProjectFormatException($"El proyecto no es válido: {error.Message}",
                ProjectFormatError.InvalidProject, innerException: error);
        }
    }
}
