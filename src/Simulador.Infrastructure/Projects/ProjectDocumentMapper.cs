using Simulador.Application;
using Simulador.Model;
using Simulador.Model.Expressions;

namespace Simulador.Infrastructure.Projects;

internal static partial class ProjectDocumentMapper
{
    internal const string Format = "simulador-project";
    private const int BaseVersion = 5;
    private const int ParameterVersion = 6;
    private const int VariantVersion = 7;
    private const int ParameterDetailsVersion = 8;
    /// <summary>Free values, milestones, measures and the parameter fields beyond the first three.</summary>
    private const int ObservationVersion = 10;
    /// <summary>Parametric families, the exponential location and continuous empirical tables.</summary>
    private const int DistributionVersion = 11;
    private const int RoutingVersion = 12;
    private const int CostVersion = 13;
    private const int TableVersion = 15;
    private const int ConveyorPointsVersion = 18;
    private const int StorageOrderVersion = 19;
    private const int AisleTrafficVersion = 20;
    private const int AgvVersion = 21;
    private const int OperatorTransportVersion = 22;
    private const int ProcessingStagesVersion = 23;
    private const int CalendarVersion = 24;
    private const int LifecycleVersion = 25;
    private const int CurrentVersion = 33;

    internal static ProjectDocument ToDocument(SimulationProject project, CancellationToken cancellationToken)
    {
        var nodes = new NodeDocument[project.Network.Nodes.Count];
        for (var i = 0; i < nodes.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            nodes[i] = ToNode(project.Network.Nodes[i]);
        }
        return new ProjectDocument
        {
            Format = Format,
            Version = VersionOf(project),
            Dashboard = project.Dashboard.HasContent ? new DashboardDocument(
                project.Dashboard.Cards.Select(c => new CardDocument(c.NodeId, c.Metric, c.Title, c.Missing)
                {
                    Tab = c.Tab == DashboardSettings.DefaultTab ? null : c.Tab,
                    Chart = c.Chart == DashboardChart.Value ? null : c.Chart,
                    Height = c.Height == 94 ? null : c.Height
                }).ToArray(), [.. project.Dashboard.Pins])
                { Tabs = project.Dashboard.Advanced ? [.. project.Dashboard.Tabs] : null } : null,
            Plan = WritePlan(project.Plan),
            Name = project.Name,
            Run = new RunDocument
            {
                TimeUnit = project.Run.TimeUnit == DurationUnit.Seconds ? null : project.Run.TimeUnit,
                ClockAsDuration = project.Run.ClockAsDuration ? true : null,
                Horizon = project.Run.Horizon,
                Calendar = WriteCalendar(project.Run.Calendar),
                Seed = project.Run.Seed,
                MaxEventsAtSameTime = project.Run.MaxEventsAtSameTime,
                MaxTransfersAtSameTime = project.Run.MaxTransfersAtSameTime,
                WarmUp = project.Run.WarmUp == 0 ? null : project.Run.WarmUp,
                Replications = project.Run.Replications == 1 ? null : project.Run.Replications
            },
            Types = project.Network.Types.Count == 0 ? null : project.Network.Types.Select(type => new EntityTypeDocument
            {
                Type = type.Type, Name = type.Name, Color = type.Color, Priority = type.Priority
            }).ToArray(),
            Parameters = project.Parameters.Count == 0 ? null : project.Parameters.Select(parameter => new ModelParameterDocument
            {
                Name = parameter.Name, NodeId = parameter.NodeId, Field = parameter.Field,
                Group = parameter.Group, Description = parameter.Description
            }).ToArray(),
            Variants = project.Variants.Count == 0 ? null : project.Variants.Select(variant => new ModelVariantDocument
            {
                Name = variant.Name, Values = new Dictionary<string, double>(variant.Values)
            }).ToArray(),
            Globals = project.Network.Globals.Count == 0 ? null
                : project.Network.Globals.Select(global => new GlobalDocument { Name = global.Name, Value = global.Value }).ToArray(),
            Milestones = project.Network.Milestones.Count == 0 ? null : project.Network.Milestones.Select(milestone => new MilestoneDocument
            {
                Name = milestone.Name, From = milestone.FromId, To = milestone.ToId
            }).ToArray(),
            Measures = project.Measures.Count == 0 ? null : project.Measures.Select(measure => new MeasureDocument
            {
                Name = measure.Name, Expression = measure.Expression, Goal = measure.Goal == MeasureGoal.None ? null : measure.Goal
            }).ToArray(),
            Experiments = project.Experiments.Count == 0 ? null
                : project.Experiments.Select(experiment => WriteExperiment(experiment, cancellationToken)).ToArray(),
            ProcessFlows = project.ProcessFlows.Count == 0 ? null : project.ProcessFlows.Select(WriteProcessFlow).ToArray(),
            Tables = project.Network.Tables.Count == 0 ? null : project.Network.Tables.Select(table =>
                new GlobalTableDocument(table.Name, table.Rows.Select(row => row.ToArray()).ToArray())).ToArray(),
            Nodes = nodes,
            Layout = project.Network.Nodes.Where(node => project.Layout?.Positions.ContainsKey(node.Id) == true)
                .Select(node => new LayoutDocument
                {
                    NodeId = node.Id, X = project.Layout!.Positions[node.Id].X, Y = project.Layout.Positions[node.Id].Y
                }).ToArray()
        };
    }

    private static int VersionOf(SimulationProject project)
    {
        if (project.Network.Nodes.Any(n => n.Profile.HasValue)) return 33;
        if (project.Network.Nodes.Any(n => n is ProcessorNodeDefinition { IsHandlingStation: true })) return 32;
        if (project.Dashboard.Advanced) return 31;
        if (project.Run.TimeUnit != DurationUnit.Seconds || project.Run.ClockAsDuration ||
            project.Network.Nodes.Any(n => n.TimeUnit.HasValue)) return 30;
        if (project.Dashboard.HasContent) return 29;
        if (project.Network.Nodes.Any(node => node is ResourceNodeDefinition { Resource.Dispatch: not ResourceDispatch.Fifo }
            or ProcessorNodeDefinition { Processor.Operators.Priority: not 0 }
            or OperatorPoolNodeDefinition { Pool.Dispatch: OperatorDispatchMode.PreemptiveTasks }
            or OperatorPoolNodeDefinition { Pool: { WalkSpeed: null, Dispatch: OperatorDispatchMode.Priority } })) return 28;
        if (project.Network.Nodes.Any(node => node.Routing.Rule == RoutingRule.ByOutput)) return 27;
        if (project.Network.Nodes.Any(node => node is ProcessorNodeDefinition { Role: not null } ||
            node is SourceNodeDefinition s && (s.Source.Quantity != 1 || s.Source.IndependentArrivals) ||
            node is ProcessorNodeDefinition m && (m.Processor.Assembly is { } recipe && (recipe.KeepParts || recipe.Parts.Any(p => p.Origin != null)) ||
                m.Processor.Stages.Any(t => t.OnStart != null || t.OnFinish != null || t.Team != null || t.Automatic || t.Priority != 0) ||
                m.Processor.Split is { UnpackLimit: not null } or { ReverseOrder: true }) ||
            node is QueueNodeDefinition q && (q.Queue.Discipline > QueueDiscipline.Priority || q.Queue.ReleaseSize != 1 ||
                q.Queue.StackItems || q.Queue.SortAttribute is not null))) return 26;
        if (project.Network.Nodes.Any(node => node.Triggers is { HasLifecycle: true })) return LifecycleVersion;
        if (project.Run.Calendar is not null ||
            project.Network.Nodes.OfType<ProcessorNodeDefinition>().Any(node => node.Processor.Shifts is { Repeats: false }))
            return CalendarVersion;
        if (project.Network.Nodes.OfType<ProcessorNodeDefinition>().Any(node =>
                node.Processor.Stages.Count > 0 || node.Processor.Assembly?.PackIntoContainer == true ||
                node.Processor.Split?.UnpackContainer == true)) return ProcessingStagesVersion;
        if (project.Network.Nodes.OfType<OperatorPoolNodeDefinition>().Any(node => node.Pool.Dispatch != OperatorDispatchMode.Fifo) ||
            OperatorTransportOrigin(project.Network.Nodes) >= 0) return OperatorTransportVersion;
        if (project.Network.Nodes.Any(node => node is TransporterPoolNodeDefinition { Fleet.Battery: not null })) return AgvVersion;
        if (project.Network.Nodes.OfType<WaypointNodeDefinition>().Any(node => node.Routing.Routes.Any(route => route.OneWay || route.Exclusive)))
            return AisleTrafficVersion;
        if (project.Network.Nodes.Any(node => node is StorageNodeDefinition { Storage.Picking: not null })) return StorageOrderVersion;
        if (project.Network.Nodes.Any(node => node is ConveyorNodeDefinition belt &&
            (!belt.Conveyor.Checkpoints.IsDefaultOrEmpty || belt.Pull is not null))) return ConveyorPointsVersion;
        if (project.Plan is { HasContent: true }) return PlanVersion;
        if (project.ProcessFlows.Count > 0) return ProcessFlowVersion;
        if (project.Network.Tables.Count > 0) return TableVersion;
        if (project.Experiments.Count > 0) return ExperimentVersion;
        if (project.Network.Nodes.Any(node => node.Cost is not null)) return CostVersion;
        if (project.Network.Nodes.Any(node => node.Pull is not null || node.Routing.Expression is not null || IsNewRouting(node.Routing.Rule)))
            return RoutingVersion;
        if (project.Network.Nodes.SelectMany(DistributionsOf).Any(NeedsDistributionVersion)) return DistributionVersion;
        if (project.Network.Globals.Count > 0 || project.Network.Milestones.Count > 0 || project.Measures.Count > 0
            || project.Parameters.Any(parameter => !IsClassicField(parameter.Field)))
            return ObservationVersion;
        if (project.Network.Nodes.Any(UsesExpressions)) return ExpressionVersion;
        if (project.Parameters.Any(parameter => parameter.Group is not null || parameter.Description is not null)) return ParameterDetailsVersion;
        if (project.Variants.Count > 0) return VariantVersion;
        return project.Parameters.Count > 0 ? ParameterVersion : BaseVersion;
    }

    private static int OperatorTransportOrigin(IReadOnlyList<FlowNodeDefinition> nodes)
    {
        var groups = nodes.OfType<OperatorPoolNodeDefinition>().Select(group => group.Id).ToHashSet(StringComparer.Ordinal);
        if (groups.Count == 0) return -1;
        for (var index = 0; index < nodes.Count; index++)
            if (nodes[index].Routing.TransporterId is { } id && groups.Contains(id)) return index;
        return -1;
    }

    private static NodeDocument ToNode(FlowNodeDefinition node) => new()
    {
        Id = node.Id,
        Profile = node.Profile,
        ValveClosed = node.ValveClosed ? true : null,
        TimeUnit = node.TimeUnit,
        Labels = node.Labels.IsDefaultOrEmpty ? null
            : node.Labels.Select(label => new LabelDocument { Name = label.Name, Value = label.InitialValue }).ToArray(),
        Triggers = WriteTriggers(node.Triggers),
        Cost = node.Cost is { } cost ? new CostDocument
        {
            PerHourWorking = cost.PerHourWorking == 0 ? null : cost.PerHourWorking,
            PerHourIdle = cost.PerHourIdle == 0 ? null : cost.PerHourIdle,
            PerPart = cost.PerPart == 0 ? null : cost.PerPart,
            PerPartHour = cost.PerPartHour == 0 ? null : cost.PerPartHour,
            PerMetre = cost.PerMetre == 0 ? null : cost.PerMetre
        } : null,
        Pull = node.Pull is { } pull ? new PullDocument { Rule = pull.Rule, Requirement = pull.Requirement?.Text, Value = pull.Value?.Text } : null,
        Kind = node switch
        {
            SourceNodeDefinition => FlowNodeKind.Source,
            QueueNodeDefinition => FlowNodeKind.Queue,
            ProcessorNodeDefinition => FlowNodeKind.Processor,
            SinkNodeDefinition => FlowNodeKind.Sink,
            OperatorPoolNodeDefinition => FlowNodeKind.Operators,
            ConveyorNodeDefinition => FlowNodeKind.Conveyor,
            TransporterPoolNodeDefinition => FlowNodeKind.Transporters,
            WaypointNodeDefinition => FlowNodeKind.Waypoint,
            StorageNodeDefinition => FlowNodeKind.Storage,
            AssignNodeDefinition => FlowNodeKind.Assign,
            WaitNodeDefinition => FlowNodeKind.Wait,
            AcquireNodeDefinition => FlowNodeKind.Acquire,
            ReleaseNodeDefinition => FlowNodeKind.Release,
            SynchronizeNodeDefinition => FlowNodeKind.Synchronize,
            ResourceNodeDefinition => FlowNodeKind.Resource,
            _ => throw new ArgumentException("Unsupported node definition.")
        },
        Assign = node is AssignNodeDefinition assign ? new AssignDocument
        {
            Changes = assign.Assign.Changes?.Select(change => new ChangeDocument
            {
                Name = change.Name, Operation = change.Operation, Type = change.Type, Value = ToDocument(change.Value)
            }).ToArray(),
            NewType = assign.Assign.NewType
        } : null,
        Wait = node is WaitNodeDefinition wait
            ? new WaitDocument { Rule = wait.Wait.Rule, Count = wait.Wait.Count, Watched = wait.Wait.WatchedId, Capacity = wait.Wait.Capacity } : null,
        Resource = node is ResourceNodeDefinition resource ? new ResourceDocument { Count = resource.Resource.Count, Dispatch = resource.Resource.Dispatch == ResourceDispatch.Fifo ? null : resource.Resource.Dispatch } : null,
        Acquire = node is AcquireNodeDefinition acquire
            ? new AcquireDocument { Resource = acquire.Acquire.ResourceId, Units = acquire.Acquire.Units, Capacity = acquire.Acquire.Capacity } : null,
        Release = node is ReleaseNodeDefinition release ? new ReleaseDocument { Resource = release.Release.ResourceId } : null,
        Synchronize = node is SynchronizeNodeDefinition synchronize ? new SynchronizeDocument { MatchAttribute = synchronize.Synchronize.MatchAttribute } : null,
        Operators = node is OperatorPoolNodeDefinition pool ? new OperatorPoolDocument
        {
            Count = pool.Pool.Count, WalkSpeed = pool.Pool.WalkSpeed, ReturnHome = pool.Pool.ReturnHome ? true : null,
            Dispatch = pool.Pool.Dispatch == OperatorDispatchMode.Fifo ? null : pool.Pool.Dispatch
        } : null,
        Transporters = node is TransporterPoolNodeDefinition fleet ? new TransporterPoolDocument
        {
            Count = fleet.Fleet.Count,
            Speed = fleet.Fleet.Speed,
            LoadTime = fleet.Fleet.LoadTime,
            UnloadTime = fleet.Fleet.UnloadTime,
            ReturnHome = fleet.Fleet.ReturnHome ? true : null,
            Capacity = fleet.Fleet.Capacity == 1 ? null : fleet.Fleet.Capacity,
            Battery = fleet.Fleet.Battery
        } : null,
        Storage = node is StorageNodeDefinition storage ? new StorageDocument
        {
            Bays = storage.Storage.Bays,
            Levels = storage.Storage.Levels,
            MinimumStay = storage.Storage.MinimumStay is { } stay ? ToDocument(stay) : null,
            Orders = storage.Storage.Picking?.Orders.ToArray()
        } : null,
        Conveyor = node is ConveyorNodeDefinition conveyor ? new ConveyorDocument
        {
            Length = conveyor.Conveyor.Length,
            Speed = conveyor.Conveyor.Speed,
            Spacing = conveyor.Conveyor.Spacing,
            Checkpoints = conveyor.Conveyor.Checkpoints.IsDefaultOrEmpty ? null : conveyor.Conveyor.Checkpoints.ToArray()
        } : null,
        Source = node is SourceNodeDefinition source ? new SourceDocument
        {
            Quantity = source.Source.Quantity == 1 ? null : source.Source.Quantity,
            IndependentArrivals = source.Source.IndependentArrivals ? true : null,
            FirstArrivalTime = source.Source.FirstArrivalTime,
            ArrivalInterval = ToDocument(source.Source.ArrivalInterval),
            Count = source.Source.Count,
            Priority = source.Source.Priority,
            Types = source.Source.Types?.Select(share => new TypeShareDocument { Type = share.Type, Weight = share.Weight }).ToArray(),
            Schedule = source.Source.Schedule is { } schedule ? new ScheduleDocument
            {
                Cycle = schedule.Cycle,
                Periods = schedule.Periods.Select(period => new WorkPeriodDocument { Start = period.Start, End = period.End }).ToArray()
            } : null,
            TableName = source.Source.TableName,
            Table = source.Source.Table is { } table ? new ArrivalTableDocument
            {
                Rows = table.Rows.Select(row => new ArrivalRowDocument { Time = row.Time, Quantity = row.Quantity, Type = row.Type }).ToArray(),
                Cycle = table.Cycle
            } : null,
            Attributes = source.Source.Attributes?.Select(attribute => new AttributeDocument
            {
                Name = attribute.Name, Type = attribute.Type, Value = ToDocument(attribute.Value)
            }).ToArray()
        } : null,
        Queue = node is QueueNodeDefinition queue ? new QueueDocument
        {
            Capacity = queue.Queue.Capacity,
            ReleaseSize = queue.Queue.ReleaseSize == 1 ? null : queue.Queue.ReleaseSize,
            ReleaseWait = queue.Queue.ReleaseWait,
            SortAttribute = queue.Queue.SortAttribute,
            StackItems = queue.Queue.StackItems ? true : null,
            Discipline = queue.Queue.Discipline
        } : null,
        Processor = node is ProcessorNodeDefinition processor ? new ProcessorDocument
        {
            ProcessingTime = ToDocument(processor.Processor.ProcessingTime),
            Role = processor.Role,
            Stages = processor.Processor.Stages.Count == 0 ? null : processor.Processor.Stages.Select(stage =>
                new ProcessingStageDocument
                {
                    Name = stage.Name, Time = ToDocument(stage.Time), OnStart = stage.OnStart, OnFinish = stage.OnFinish,
                    Priority = stage.Priority == 0 ? null : stage.Priority, Automatic = stage.Automatic ? true : null,
                    Team = stage.Team is { } group ? new OperatorUseDocument { PoolId = group.PoolId, Count = group.Count, Mode = group.Mode } : null
                }).ToArray(),
            TimesByType = processor.Processor.TimesByType?.Select(time => new TypeTimeDocument
            {
                Type = time.Type, Time = ToDocument(time.Time)
            }).ToArray(),
            Breakdowns = processor.Processor.Breakdowns is { } breakdowns ? new BreakdownDocument
            {
                TimeBetweenFailures = ToDocument(breakdowns.TimeBetweenFailures),
                RepairTime = ToDocument(breakdowns.RepairTime)
            } : null,
            Setup = processor.Processor.Setup is { } setup ? new SetupDocument { Mode = setup.Mode, Time = ToDocument(setup.Time) } : null,
            Batch = processor.Processor.Batch is { } batch ? new BatchDocument { Size = batch.Size, MaxWait = batch.MaxWait } : null,
            Assembly = processor.Processor.Assembly is { } assembly ? new AssemblyDocument
            {
                OutputType = assembly.OutputType,
                PackIntoContainer = assembly.PackIntoContainer ? true : null,
                KeepParts = assembly.KeepParts ? true : null,
                Parts = assembly.Parts.Select(part => new PartCountDocument { Origin = part.Origin, Type = part.Type, Count = part.Count }).ToArray()
            } : null,
            Split = processor.Processor.Split is { } split ? new SplitDocument
            {
                UnpackLimit = split.UnpackLimit, ReverseOrder = split.ReverseOrder ? true : null,
                Count = split.Count, OutputType = split.OutputType, UnpackContainer = split.UnpackContainer ? true : null
            } : null,
            OperatorPriority = processor.Processor.Operators is { Priority: not 0 } assigned ? assigned.Priority : null,
            Operators = processor.Processor.Operators is { } use
                ? new OperatorUseDocument { PoolId = use.PoolId, Count = use.Count, Mode = use.Mode } : null,
            Capacity = processor.Processor.Capacity == 1 ? null : processor.Processor.Capacity,
            Shifts = processor.Processor.Shifts is { } shifts ? new ShiftsDocument
            {
                Cycle = shifts.Cycle,
                Repeats = shifts.Repeats ? null : false,
                Periods = shifts.Periods.Select(period => new WorkPeriodDocument { Start = period.Start, End = period.End }).ToArray(),
                AtEnd = shifts.AtEnd == ShiftEnd.Finish ? null : shifts.AtEnd
            } : null,
            TimeAttribute = processor.Processor.TimeAttribute
        } : null,
        Routing = node is SinkNodeDefinition or OperatorPoolNodeDefinition or TransporterPoolNodeDefinition or ResourceNodeDefinition ? null : new RoutingDocument
        {
            Rule = node.Routing.Rule,
            Expression = node.Routing.Expression?.Text,
            Transporter = node.Routing.TransporterId,
            Routes = node.Routing.Routes.Select(route => new RouteDocument
            {
                TargetId = route.TargetId,
                Weight = route.Weight,
                Type = route.Type,
                ConditionText = route.ConditionExpression?.Text,
                OneWay = route.OneWay ? true : null,
                Exclusive = route.Exclusive ? true : null,
                Condition = route.Condition is { } condition
                    ? new ConditionDocument { Attribute = condition.Attribute, Comparison = condition.Comparison, Value = condition.Value } : null
            }).ToArray()
        }
    };

    internal static SimulationProject FromDocument(ProjectDocument document, CancellationToken cancellationToken)
    {
        if (document.Format != Format)
            throw new ProjectFormatException("El archivo no es un proyecto de Simulador.", ProjectFormatError.InvalidProject, "$.format");
        if (document.Version is < 1 or > CurrentVersion)
            throw new ProjectFormatException($"Versión de proyecto no compatible: {document.Version}. Se admiten de la 1 a la {CurrentVersion}.",
                ProjectFormatError.UnsupportedVersion, "$.version");
        if (document.Version < 30 && (document.Run.TimeUnit != null || document.Run.ClockAsDuration != null ||
            document.Nodes.Any(n => n?.TimeUnit != null)))
            throw new ProjectFormatException("Las unidades de tiempo requieren la versión 30.", ProjectFormatError.InvalidProject, "$.version");
        if (document.Dashboard is { } board && (document.Version < 29 || board.Cards is null ||
            board.Pins is null || board.Cards.Any(c => c is null)))
            throw new ProjectFormatException("El tablero requiere versión 29, tarjetas e indicadores válidos.",
                ProjectFormatError.InvalidProject, "$.dashboard");
        if (document.Version < 31 && document.Dashboard is { } legacy && (legacy.Tabs != null ||
            legacy.Cards.Any(c => c.Chart != null || c.Height != null || c.Tab != null || c.Metric == "Blocked")))
            throw new ProjectFormatException("Las pestañas y gráficas requieren la versión 31.", ProjectFormatError.InvalidProject, "$.dashboard");
        if (document.Version < PlanVersion && document.Plan is not null)
            throw new ProjectFormatException("El plano calibrado requiere la versión 17.", ProjectFormatError.InvalidProject, "$.plan");
        if (document.Version < ProcessFlowVersion && document.ProcessFlows is not null)
            throw new ProjectFormatException($"Los flujos de fichas requieren la versión {ProcessFlowVersion}.",
                ProjectFormatError.InvalidProject, "$.processFlows");
        if (document.Version < TableVersion && document.Tables is not null)
            throw new ProjectFormatException("Las tablas globales requieren la versión 15.", ProjectFormatError.InvalidProject, "$.tables");
        if (document.Version < ExperimentVersion && document.Experiments is not null)
            throw new ProjectFormatException($"Los experimentos guardados requieren la versión {ExperimentVersion}.",
                ProjectFormatError.InvalidProject, "$.experiments");
        if (document.Version < ObservationVersion)
        {
            if (document.Globals is not null) throw RequiresObservations("$.globals");
            if (document.Milestones is not null) throw RequiresObservations("$.milestones");
            if (document.Measures is not null) throw RequiresObservations("$.measures");
        }
        if (document.Version < ParameterVersion && document.Parameters is not null)
            throw new ProjectFormatException("Los parámetros del modelo requieren la versión 6.", ProjectFormatError.InvalidProject, "$.parameters");
        if (document.Version < VariantVersion && document.Variants is not null)
            throw new ProjectFormatException("Las variantes requieren la versión 7.", ProjectFormatError.InvalidProject, "$.variants");
        if ((document.Version == 1 && document.Layout is not null) || (document.Version >= 2 && document.Layout is null))
            throw new ProjectFormatException("La distribución no corresponde a la versión del proyecto.", ProjectFormatError.InvalidProject, "$.layout");

        if (document.Version < 4 && (document.Run.WarmUp is not null || document.Run.Replications is not null))
            throw new ProjectFormatException($"El calentamiento y las réplicas requieren la versión 4; este archivo es versión {document.Version}.",
                ProjectFormatError.InvalidProject, document.Run.WarmUp is not null ? "$.run.warmUp" : "$.run.replications");
        if (document.Version < 4 && document.Types is not null) throw RequiresVersion4(document.Version, "$.types");
        var types = document.Types?.Select((type, i) => type is null
            ? throw new ProjectFormatException("Un tipo de producto no puede ser null.", ProjectFormatError.InvalidProject, $"$.types[{i}]")
            : new EntityTypeDefinition(type.Type, type.Name) { Color = type.Color, Priority = type.Priority }).ToArray() ?? [];
        if (document.Version < CalendarVersion && document.Run.Calendar is not null)
            throw new ProjectFormatException("El calendario de la corrida requiere la versión 24.", ProjectFormatError.InvalidProject, "$.run.calendar");
        var nodes = new FlowNodeDefinition[document.Nodes.Length];
        for (var i = 0; i < nodes.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var node = document.Nodes[i];
            if (node is null) throw InvalidNode(i);
            if (document.Version < TableVersion && node.Source?.TableName is not null)
                throw new ProjectFormatException("La tabla compartida requiere la versión 15.", ProjectFormatError.InvalidProject, $"$.nodes[{i}].source.tableName");
            if (document.Version < CostVersion && node.Cost is not null)
                throw new ProjectFormatException($"Los costos requieren la versión {CostVersion}.",
                    ProjectFormatError.InvalidProject, $"$.nodes[{i}].cost");
            if (document.Version < 28 && (node.Resource?.Dispatch is not null || node.Processor?.OperatorPriority is not null ||
                node.Operators is { Dispatch: OperatorDispatchMode.PreemptiveTasks } or { WalkSpeed: null, Dispatch: OperatorDispatchMode.Priority }))
            {
                var field = node.Resource?.Dispatch is not null ? "resource.dispatch" :
                    node.Processor?.OperatorPriority is not null ? "processor.operatorPriority" : "operators.dispatch";
                throw new ProjectFormatException("Estas reglas de asignación requieren la versión 28.",
                    ProjectFormatError.InvalidProject, $"$.nodes[{i}].{field}");
            }
            if (node.Processor is { OperatorPriority: not null, Operators: null })
                throw new ProjectFormatException("Asigna un grupo antes de indicar la prioridad.", ProjectFormatError.InvalidProject, $"$.nodes[{i}].processor.operatorPriority");
            if (document.Version < 27 && node.Routing?.Rule == RoutingRule.ByOutput)
                throw new ProjectFormatException("Separar destinos requiere la versión 27.", ProjectFormatError.InvalidProject, $"$.nodes[{i}].routing.rule");
            if (document.Version < 26 && (node.Source?.Quantity is not null || node.Source?.IndependentArrivals is not null ||
                node.Processor?.Assembly?.KeepParts is not null || node.Processor?.Assembly?.Parts?.Any(p => p?.Origin is not null) == true ||
                node.Processor?.Split?.UnpackLimit is not null || node.Processor?.Split?.ReverseOrder is not null ||
                node.Processor?.Stages?.Any(t => t?.OnStart is not null || t?.OnFinish is not null || t?.Team is not null || t?.Automatic is not null || t?.Priority is not null) == true ||
                node.Processor?.Role is not null || node.Queue is { } line &&
                (line.Discipline > QueueDiscipline.Priority || line.ReleaseSize is not null || line.ReleaseWait is not null ||
                    line.SortAttribute is not null || line.StackItems is not null)))
                throw new ProjectFormatException("Las opciones avanzadas de producción requieren la versión 26.", ProjectFormatError.InvalidProject, $"$.nodes[{i}]");
            if ((document.Version < 33 && (node.Profile != null || node.ValveClosed != null)) ||
                (node.ValveClosed != null && node.Profile != FlowProfile.Valve))
                throw new ProjectFormatException("Revisa el perfil y la versión de personas y fluidos (33).", ProjectFormatError.InvalidProject, $"$.nodes[{i}].profile");
            if (document.Version < 32 && node.Processor?.Role is StationRole.Robot or StationRole.Crane or StationRole.Elevator)
                throw new ProjectFormatException("Las estaciones de manipulación requieren la versión 32.", ProjectFormatError.InvalidProject, $"$.nodes[{i}].processor.role");
            if (document.Version < CalendarVersion && node.Processor?.Shifts?.Repeats is not null)
                throw new ProjectFormatException("Un horario sin repetición requiere la versión 24.", ProjectFormatError.InvalidProject,
                    $"$.nodes[{i}].processor.shifts.repeats");
            if (document.Version < ProcessingStagesVersion && node.Processor is { } processor)
            {
                var field = processor.Stages is not null ? "stages"
                    : processor.Assembly?.PackIntoContainer is not null ? "assembly.packIntoContainer"
                    : processor.Split?.UnpackContainer is not null ? "split.unpackContainer" : null;
                if (field is not null)
                    throw new ProjectFormatException("Las etapas y los contenedores requieren la versión 23.", ProjectFormatError.InvalidProject,
                        $"$.nodes[{i}].processor.{field}");
            }
            if (document.Version < OperatorTransportVersion && node.Operators?.Dispatch is not null)
                throw new ProjectFormatException("La regla de despacho de operarios requiere la versión 22.", ProjectFormatError.InvalidProject,
                    $"$.nodes[{i}].operators.dispatch");
            if (document.Version < AgvVersion && node.Transporters?.Battery is not null)
                throw new ProjectFormatException("La batería AGV requiere la versión 21.", ProjectFormatError.InvalidProject,
                    $"$.nodes[{i}].transporters.battery");
            if (document.Version < StorageOrderVersion && node.Storage?.Orders is not null)
                throw new ProjectFormatException("La salida por pedido requiere la versión 19.", ProjectFormatError.InvalidProject, $"$.nodes[{i}].storage.orders");
            if (document.Version < ConveyorPointsVersion && node.Kind == FlowNodeKind.Conveyor && (node.Conveyor?.Checkpoints is not null || node.Pull is not null))
                throw new ProjectFormatException("Los puntos y las uniones con Jalar en cintas requieren la versión 18.",
                    ProjectFormatError.InvalidProject, $"$.nodes[{i}].conveyor");
            if (document.Version < RoutingVersion && node.Pull is not null) throw RequiresRouting($"$.nodes[{i}].pull");
            if (document.Version < 4) RejectTypeFields(node, i, document.Version);
            if (document.Version < 5) RejectLogicFields(node, i, document.Version);
            var routing = ReadRouting(node.Routing, i, document.Version);
            if (node.Operators is not null && node.Kind != FlowNodeKind.Operators) throw InvalidNode(i);
            if (node.Conveyor is not null && node.Kind != FlowNodeKind.Conveyor) throw InvalidNode(i);
            if (node.Transporters is not null && node.Kind != FlowNodeKind.Transporters) throw InvalidNode(i);
            if (node.Storage is not null && node.Kind != FlowNodeKind.Storage) throw InvalidNode(i);
            if ((node.Assign is not null && node.Kind != FlowNodeKind.Assign) || (node.Wait is not null && node.Kind != FlowNodeKind.Wait)
                || (node.Resource is not null && node.Kind != FlowNodeKind.Resource) || (node.Acquire is not null && node.Kind != FlowNodeKind.Acquire)
                || (node.Release is not null && node.Kind != FlowNodeKind.Release) || (node.Synchronize is not null && node.Kind != FlowNodeKind.Synchronize))
                throw InvalidNode(i);
            // The settings of a logic block are its only ones.
            var plain = node.Source is null && node.Queue is null && node.Processor is null;
            nodes[i] = node.Kind switch
            {
                FlowNodeKind.Source when node.Source is { } s && node.Queue is null && node.Processor is null && routing is not null =>
                    new SourceNodeDefinition(node.Id, new SourceDefinition(s.FirstArrivalTime,
                        ReadDistribution(s.ArrivalInterval, document.Version, $"$.nodes[{i}].source.arrivalInterval"), s.Count, s.Priority)
                        {
                            Quantity = s.Quantity ?? 1, IndependentArrivals = s.IndependentArrivals ?? false,
                            Types = ReadShares(s.Types, i),
                            Schedule = s.Schedule is { } schedule
                                ? new ShiftDefinition(schedule.Cycle, ReadPeriods(schedule.Periods, $"$.nodes[{i}].source.schedule.periods")) : null,
                            TableName = s.TableName,
                            Table = s.Table is { } table ? new ArrivalTable(ReadRows(table.Rows, i)) { Cycle = table.Cycle } : null,
                            Attributes = ReadAttributes(s.Attributes, i, document.Version)
                        }, routing),
                FlowNodeKind.Queue when node.Queue is { } q && node.Source is null && node.Processor is null && routing is not null =>
                    new QueueNodeDefinition(node.Id, new QueueDefinition(q.Capacity, q.Discipline)
                    {
                        ReleaseSize = q.ReleaseSize ?? 1, ReleaseWait = q.ReleaseWait, SortAttribute = q.SortAttribute, StackItems = q.StackItems ?? false
                    }, routing),
                FlowNodeKind.Processor when node.Processor is { } p && node.Source is null && node.Queue is null && routing is not null =>
                    new ProcessorNodeDefinition(node.Id, new ProcessorDefinition(
                        ReadDistribution(p.ProcessingTime, document.Version, $"$.nodes[{i}].processor.processingTime"))
                        {
                            TimesByType = ReadTimes(p.TimesByType, i, document.Version),
                            Stages = ReadStages(p.Stages, i, document.Version),
                            Breakdowns = p.Breakdowns is { } b ? new BreakdownDefinition(
                                ReadDistribution(b.TimeBetweenFailures, document.Version, $"$.nodes[{i}].processor.breakdowns.timeBetweenFailures"),
                                ReadDistribution(b.RepairTime, document.Version, $"$.nodes[{i}].processor.breakdowns.repairTime")) : null,
                            Setup = p.Setup is { } setup ? new SetupDefinition(
                                ReadDistribution(setup.Time, document.Version, $"$.nodes[{i}].processor.setup.time"), setup.Mode) : null,
                            Batch = p.Batch is { } batch ? new BatchDefinition(batch.Size, batch.MaxWait) : null,
                            Assembly = p.Assembly is { } assembly ? new AssemblyDefinition(assembly.OutputType, ReadParts(assembly.Parts, i))
                                { KeepParts = assembly.KeepParts ?? false, PackIntoContainer = assembly.PackIntoContainer ?? false } : null,
                            Split = p.Split is { } split ? new SplitDefinition(split.Count, split.OutputType) { UnpackContainer = split.UnpackContainer ?? false, UnpackLimit = split.UnpackLimit, ReverseOrder = split.ReverseOrder ?? false } : null,
                            Operators = p.Operators is { } use ? new OperatorUse(use.PoolId, use.Count, use.Mode) { Priority = p.OperatorPriority ?? 0 } : null,
                            Capacity = p.Capacity ?? 1,
                            Shifts = p.Shifts is { } shifts ? new ShiftDefinition(shifts.Cycle, ReadPeriods(shifts.Periods, $"$.nodes[{i}].processor.shifts.periods"))
                                { AtEnd = shifts.AtEnd ?? ShiftEnd.Finish, Repeats = shifts.Repeats ?? true } : null,
                            TimeAttribute = p.TimeAttribute
                        }, routing) { Role = p.Role },
                FlowNodeKind.Sink when node.Source is null && node.Queue is null && node.Processor is null && routing is null =>
                    new SinkNodeDefinition(node.Id),
                FlowNodeKind.Operators when node.Operators is { } o && node.Source is null && node.Queue is null && node.Processor is null
                    && routing is null =>
                    new OperatorPoolNodeDefinition(node.Id, new OperatorPoolDefinition(o.Count, o.WalkSpeed)
                    {
                        ReturnHome = o.ReturnHome ?? false, Dispatch = o.Dispatch ?? OperatorDispatchMode.Fifo
                    }),
                FlowNodeKind.Conveyor when node.Conveyor is { } c && node.Source is null && node.Queue is null && node.Processor is null
                    && routing is not null =>
                    new ConveyorNodeDefinition(node.Id, new ConveyorDefinition(c.Length, c.Speed, c.Spacing)
                    { Checkpoints = [.. c.Checkpoints ?? []] }, routing),
                FlowNodeKind.Transporters when node.Transporters is { } t && node.Source is null && node.Queue is null && node.Processor is null
                    && routing is null =>
                    new TransporterPoolNodeDefinition(node.Id, new TransporterPoolDefinition(t.Count, t.Speed, t.LoadTime, t.UnloadTime)
                        { ReturnHome = t.ReturnHome ?? false, Capacity = t.Capacity ?? 1, Battery = t.Battery }),
                FlowNodeKind.Storage when node.Storage is { } st && node.Source is null && node.Queue is null && node.Processor is null
                    && routing is not null =>
                    new StorageNodeDefinition(node.Id, new StorageDefinition(st.Bays, st.Levels,
                        st.MinimumStay is { } stay ? ReadDistribution(stay, document.Version, $"$.nodes[{i}].storage.minimumStay") : null)
                    { Picking = st.Orders is { } orders ? new StoragePickPlan(orders) : null }, routing),
                FlowNodeKind.Waypoint when node.Source is null && node.Queue is null && node.Processor is null && routing is not null =>
                    new WaypointNodeDefinition(node.Id, routing),
                FlowNodeKind.Assign when node.Assign is { } a && plain && routing is not null =>
                    new AssignNodeDefinition(node.Id, new AssignDefinition { Changes = ReadChanges(a.Changes, i, document.Version), NewType = a.NewType }, routing),
                FlowNodeKind.Wait when node.Wait is { } w && plain && routing is not null =>
                    new WaitNodeDefinition(node.Id, new WaitDefinition(w.Rule, w.Count, w.Watched, w.Capacity), routing),
                FlowNodeKind.Resource when node.Resource is { } r && plain && routing is null =>
                    new ResourceNodeDefinition(node.Id, new ResourceDefinition(r.Count) { Dispatch = r.Dispatch ?? ResourceDispatch.Fifo }),
                FlowNodeKind.Acquire when node.Acquire is { } t && plain && routing is not null =>
                    new AcquireNodeDefinition(node.Id, new AcquireDefinition(t.Resource, t.Units, t.Capacity), routing),
                FlowNodeKind.Release when node.Release is { } g && plain && routing is not null =>
                    new ReleaseNodeDefinition(node.Id, new ReleaseDefinition(g.Resource), routing),
                FlowNodeKind.Synchronize when node.Synchronize is { } y && plain && routing is not null =>
                    new SynchronizeNodeDefinition(node.Id, new SynchronizeDefinition(y.MatchAttribute), routing),
                _ => throw InvalidNode(i)
            };
            if (node.Profile is { } profile) nodes[i] = nodes[i] with { Profile = profile, ValveClosed = node.ValveClosed ?? false };
            if (node.TimeUnit is { } unit) nodes[i] = nodes[i] with { TimeUnit = unit };
            if (node.Labels is not null || node.Triggers is not null)
                nodes[i] = ReadCustomLogic(nodes[i], node, i, document.Version);
            if (node.Cost is { } cost)
                nodes[i] = nodes[i] with { Cost = new(cost.PerHourWorking ?? 0, cost.PerHourIdle ?? 0,
                    cost.PerPart ?? 0, cost.PerPartHour ?? 0, cost.PerMetre ?? 0) };
            if (node.Pull is { } pull)
                nodes[i] = nodes[i] with { Pull = new(pull.Rule)
                {
                    Requirement = pull.Requirement is { } requirement ? new(requirement) : null,
                    Value = pull.Value is { } value ? new(value) : null
                } };
        }
        if (document.Version < OperatorTransportVersion && OperatorTransportOrigin(nodes) is var origin && origin >= 0)
            throw new ProjectFormatException("El transporte con operarios requiere la versión 22.", ProjectFormatError.InvalidProject,
                $"$.nodes[{origin}].routing.transporter");
        ProjectLayout? layout = null;
        if (document.Layout is { } entries)
        {
            var positions = new List<KeyValuePair<string, NodePosition>>(entries.Length);
            for (var i = 0; i < entries.Length; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var entry = entries[i] ?? throw new ProjectFormatException("Posición inválida.", ProjectFormatError.InvalidProject, $"$.layout[{i}]");
                var position = new NodePosition(entry.X, entry.Y);
                position.Validate();
                // Versions 2–3 kept the top-left corner of the old card in pixels; version 4 keeps centres in metres.
                positions.Add(new(entry.NodeId, document.Version < 4 ? PlantGeometry.FromLegacyPixels(position) : position));
            }
            layout = new ProjectLayout(positions);
        }
        var globals = (document.Globals ?? []).Select((global, i) => global is null
            ? throw new ProjectFormatException("Se esperaba un valor libre.", ProjectFormatError.InvalidProject, $"$.globals[{i}]")
            : new GlobalValue(global.Name, global.Value)).ToArray();
        var milestones = (document.Milestones ?? []).Select((milestone, i) => milestone is null
            ? throw new ProjectFormatException("Se esperaba un hito.", ProjectFormatError.InvalidProject, $"$.milestones[{i}]")
            : new MilestoneDefinition(milestone.Name, milestone.From, milestone.To)).ToArray();
        var measures = (document.Measures ?? []).Select((measure, i) => measure is null
            ? throw new ProjectFormatException("Se esperaba una medida.", ProjectFormatError.InvalidProject, $"$.measures[{i}]")
            : new ProjectMeasure(measure.Name, measure.Expression, measure.Goal ?? MeasureGoal.None)).ToArray();
        return new SimulationProject(document.Name, new NetworkDefinition(nodes) { Types = types, Globals = globals, Milestones = milestones,
            Tables = (document.Tables ?? []).Select(table => table is null ? throw new ArgumentException("Se esperaba una tabla.")
                : new GlobalTable(table.Name, table.Rows)).ToArray() },
            new RunSettings(document.Run.Horizon,
            document.Run.Seed, document.Run.MaxEventsAtSameTime, document.Run.MaxTransfersAtSameTime)
        {
            TimeUnit = document.Run.TimeUnit ?? DurationUnit.Seconds,
            ClockAsDuration = document.Run.ClockAsDuration ?? false,
            WarmUp = document.Run.WarmUp ?? 0,
            Calendar = ReadCalendar(document.Run.Calendar),
            Replications = document.Run.Replications ?? 1
        }, layout)
        {
            Dashboard = document.Dashboard is { } settings ? new DashboardSettings(
                settings.Cards.Select(c => new DashboardCard(c.NodeId, c.Metric, c.Title, c.Missing,
                    c.Tab ?? DashboardSettings.DefaultTab, c.Chart ?? DashboardChart.Value, c.Height ?? 94)), settings.Pins, settings.Tabs)
                : DashboardSettings.Empty,
            Plan = ReadPlan(document.Plan),
            Parameters = (document.Parameters ?? []).Select((parameter, index) => ReadParameter(parameter, index, document.Version)).ToArray(),
            Variants = (document.Variants ?? []).Select((variant, index) => variant is null
                ? throw new ProjectFormatException("Se esperaba una variante.", ProjectFormatError.InvalidProject, $"$.variants[{index}]")
                : new ModelScenario(variant.Name, variant.Values)).ToArray(),
            ProcessFlows = (document.ProcessFlows ?? []).Select(ReadProcessFlow).ToArray(),
            Measures = measures,
            Experiments = (document.Experiments ?? []).Select((experiment, index) => ReadExperiment(experiment, index, cancellationToken)).ToArray()
        };
    }

    /// <summary>The fields parameters had before version 10.</summary>
    private static bool IsClassicField(ModelParameterField field) =>
        field is ModelParameterField.OperatorCount or ModelParameterField.ConveyorSpeed or ModelParameterField.ProcessingTime;

    private static ProjectFormatException RequiresObservations(string path) =>
        new("Los valores libres, los hitos, las medidas y los nuevos campos de parámetro requieren la versión 10.", ProjectFormatError.InvalidProject, path);

    private static ModelParameter ReadParameter(ModelParameterDocument? parameter, int index, int version)
    {
        var path = $"$.parameters[{index}]";
        if (parameter is null)
            throw new ProjectFormatException("Se esperaba un parámetro del modelo.", ProjectFormatError.InvalidProject, path);
        if (version < ParameterDetailsVersion && (parameter.Group is not null || parameter.Description is not null))
            throw new ProjectFormatException("El grupo y la descripción requieren la versión 8.", ProjectFormatError.InvalidProject, path);
        if (version < ObservationVersion && !IsClassicField(parameter.Field)) throw RequiresObservations(path + ".field");
        return new ModelParameter(parameter.Name, parameter.NodeId, parameter.Field)
        {
            Group = parameter.Group, Description = parameter.Description
        };
    }

    private static RoutingDefinition? ReadRouting(RoutingDocument? routing, int nodeIndex, int version)
    {
        if (routing is null) return null;
        if (version < RoutingVersion)
        {
            if (IsNewRouting(routing.Rule)) throw RequiresRouting($"$.nodes[{nodeIndex}].routing.rule");
            if (routing.Expression is not null) throw RequiresRouting($"$.nodes[{nodeIndex}].routing.expression");
        }
        var routes = new RouteDefinition[routing.Routes.Length];
        for (var i = 0; i < routes.Length; i++)
        {
            var route = routing.Routes[i];
            if (route is null)
                throw new ProjectFormatException("Una ruta no puede ser null.", ProjectFormatError.InvalidProject,
                    $"$.nodes[{nodeIndex}].routing.routes[{i}]");
            if (version < AisleTrafficVersion && (route.OneWay is not null || route.Exclusive is not null))
                throw new ProjectFormatException("El sentido único y los tramos exclusivos requieren la versión 20.", ProjectFormatError.InvalidProject,
                    $"$.nodes[{nodeIndex}].routing.routes[{i}]");
            if (route.ConditionText is not null)
            {
                var path = $"$.nodes[{nodeIndex}].routing.routes[{i}].conditionText";
                if (version < ExpressionVersion) throw RequiresExpressions(path);
                if (route.Condition is not null)
                    throw new ProjectFormatException("Una ruta admite una sola condición.", ProjectFormatError.InvalidProject, path);
            }
            routes[i] = new RouteDefinition(route.TargetId, route.Weight, route.Type)
            {
                Condition = route.Condition is { } condition ? new AttributeCondition(condition.Attribute, condition.Comparison, condition.Value) : null,
                ConditionExpression = route.ConditionText is { } text ? new ExpressionDefinition(text) : null,
                OneWay = route.OneWay ?? false,
                Exclusive = route.Exclusive ?? false
            };
        }
        return new RoutingDefinition(routing.Rule, routes)
        {
            TransporterId = routing.Transporter,
            Expression = routing.Expression is { } expression ? new(expression) : null
        };
    }

    private static bool IsNewRouting(RoutingRule rule) =>
        rule is RoutingRule.FirstAvailable or RoutingRule.RandomAvailable or RoutingRule.ByExpression;

    private static ProjectFormatException RequiresRouting(string path) =>
        new($"Las reglas de envío nuevas y jalar piezas requieren la versión {RoutingVersion}.", ProjectFormatError.InvalidProject, path);

    private static void RejectTypeFields(NodeDocument node, int index, int version)
    {
        string? path = node.Source?.Types is not null ? $"$.nodes[{index}].source.types"
            : node.Source?.Schedule is not null ? $"$.nodes[{index}].source.schedule"
            : node.Source?.Table is not null ? $"$.nodes[{index}].source.table"
            : node.Processor?.TimesByType is not null ? $"$.nodes[{index}].processor.timesByType"
            : node.Processor?.Breakdowns is not null ? $"$.nodes[{index}].processor.breakdowns"
            : node.Processor?.Setup is not null ? $"$.nodes[{index}].processor.setup"
            : node.Processor?.Batch is not null ? $"$.nodes[{index}].processor.batch"
            : node.Processor?.Assembly is not null ? $"$.nodes[{index}].processor.assembly"
            : node.Processor?.Split is not null ? $"$.nodes[{index}].processor.split"
            : node.Processor?.Operators is not null ? $"$.nodes[{index}].processor.operators"
            : node.Processor?.Capacity is not null ? $"$.nodes[{index}].processor.capacity"
            : node.Processor?.Shifts is not null ? $"$.nodes[{index}].processor.shifts"
            : node.Source?.Attributes is not null ? $"$.nodes[{index}].source.attributes"
            : node.Processor?.TimeAttribute is not null ? $"$.nodes[{index}].processor.timeAttribute"
            : node.Kind is FlowNodeKind.Operators or FlowNodeKind.Conveyor or FlowNodeKind.Transporters or FlowNodeKind.Waypoint or FlowNodeKind.Storage ? $"$.nodes[{index}].kind"
            : node.Routing?.Transporter is not null ? $"$.nodes[{index}].routing.transporter"
            : node.Routing?.Rule is RoutingRule.ByType or RoutingRule.ByAttribute ? $"$.nodes[{index}].routing.rule"
            : node.Routing?.Routes.Any(route => route?.Type is not null || route?.Condition is not null) == true ? $"$.nodes[{index}].routing.routes"
            : null;
        if (path is not null) throw RequiresVersion4(version, path);
    }

    private static void RejectLogicFields(NodeDocument node, int index, int version)
    {
        string? path = node.Kind is FlowNodeKind.Assign or FlowNodeKind.Wait or FlowNodeKind.Acquire or FlowNodeKind.Release
                or FlowNodeKind.Synchronize or FlowNodeKind.Resource ? $"$.nodes[{index}].kind"
            : node.Assign is not null ? $"$.nodes[{index}].assign"
            : node.Wait is not null ? $"$.nodes[{index}].wait"
            : node.Resource is not null ? $"$.nodes[{index}].resource"
            : node.Acquire is not null ? $"$.nodes[{index}].acquire"
            : node.Release is not null ? $"$.nodes[{index}].release"
            : node.Synchronize is not null ? $"$.nodes[{index}].synchronize"
            : null;
        if (path is not null)
            throw new ProjectFormatException(
                $"Los bloques de lógica (asignar, esperar, tomar y soltar recurso, sincronizar) y los recursos requieren la versión 5; este archivo es versión {version}.",
                ProjectFormatError.InvalidProject, path);
    }

    private static AttributeChange[]? ReadChanges(ChangeDocument[]? changes, int nodeIndex, int version) => changes?.Select((change, i) =>
    {
        var path = $"$.nodes[{nodeIndex}].assign.changes[{i}]";
        if (change is null) throw new ProjectFormatException("Un cambio de atributo no puede ser null.", ProjectFormatError.InvalidProject, path);
        return new AttributeChange(change.Name, change.Operation, ReadDistribution(change.Value, version, path + ".value")) { Type = change.Type };
    }).ToArray();

    private static ProjectFormatException RequiresVersion4(int version, string path) => new(
        $"Los tipos de entidad, las averías, la preparación, los lotes, el ensamblaje, la separación, los operarios, las cintas, los transportadores, los puntos de paso, los almacenes, las máquinas con varias piezas a la vez, los turnos, los horarios y tablas de llegadas, el catálogo de tipos y los atributos requieren la versión 4; este archivo es versión {version}.",
        ProjectFormatError.InvalidProject, path);

    private static AttributeAssignment[]? ReadAttributes(AttributeDocument[]? attributes, int nodeIndex, int version) => attributes?.Select((attribute, i) =>
    {
        var path = $"$.nodes[{nodeIndex}].source.attributes[{i}]";
        if (attribute is null) throw new ProjectFormatException("Un atributo no puede ser null.", ProjectFormatError.InvalidProject, path);
        return new AttributeAssignment(attribute.Name, ReadDistribution(attribute.Value, version, path + ".value")) { Type = attribute.Type };
    }).ToArray();

    private static TypeShare[]? ReadShares(TypeShareDocument[]? shares, int nodeIndex) => shares?.Select((share, i) =>
        share is null
            ? throw new ProjectFormatException("Un tipo no puede ser null.", ProjectFormatError.InvalidProject, $"$.nodes[{nodeIndex}].source.types[{i}]")
            : new TypeShare(share.Type, share.Weight)).ToArray();

    private static WorkPeriod[] ReadPeriods(WorkPeriodDocument[] periods, string path) => periods.Select((period, i) =>
        period is null
            ? throw new ProjectFormatException("Un periodo de trabajo no puede ser null.", ProjectFormatError.InvalidProject, $"{path}[{i}]")
            : new WorkPeriod(period.Start, period.End)).ToArray();

    private static ArrivalRow[] ReadRows(ArrivalRowDocument[] rows, int nodeIndex) => rows.Select((row, i) =>
        row is null
            ? throw new ProjectFormatException("Una fila de la tabla de llegadas no puede ser null.", ProjectFormatError.InvalidProject,
                $"$.nodes[{nodeIndex}].source.table.rows[{i}]")
            : new ArrivalRow(row.Time, row.Quantity, row.Type)).ToArray();

    private static PartCount[] ReadParts(PartCountDocument[] parts, int nodeIndex) => parts.Select((part, i) =>
        part is null
            ? throw new ProjectFormatException("Una pieza de la receta no puede ser null.", ProjectFormatError.InvalidProject,
                $"$.nodes[{nodeIndex}].processor.assembly.parts[{i}]")
            : new PartCount(part.Type, part.Count) { Origin = part.Origin }).ToArray();

    private static TypeTime[]? ReadTimes(TypeTimeDocument[]? times, int nodeIndex, int version) => times?.Select((time, i) =>
    {
        var path = $"$.nodes[{nodeIndex}].processor.timesByType[{i}]";
        if (time is null) throw new ProjectFormatException("Un tiempo por tipo no puede ser null.", ProjectFormatError.InvalidProject, path);
        return new TypeTime(time.Type, ReadDistribution(time.Time, version, path + ".time"));
    }).ToArray();

    private static ProcessingStage[] ReadStages(ProcessingStageDocument[]? stages, int nodeIndex, int version) =>
        stages?.Select((stage, i) =>
        {
            var path = $"$.nodes[{nodeIndex}].processor.stages[{i}]";
            if (stage is null || string.IsNullOrWhiteSpace(stage.Name) || stage.Time is null)
                throw new ProjectFormatException("La etapa necesita nombre y duración.", ProjectFormatError.InvalidProject, path);
            return new ProcessingStage(stage.Name, ReadDistribution(stage.Time, version, path + ".time"))
            {
                OnStart = stage.OnStart, OnFinish = stage.OnFinish, Automatic = stage.Automatic ?? false, Priority = stage.Priority ?? 0,
                Team = stage.Team is { } team ? new OperatorUse(team.PoolId, team.Count, team.Mode) : null
            };
        }).ToArray() ?? [];

    private static DistributionDocument ToDocument(Distribution distribution) => distribution switch
    {
        ConstantDistribution c => Numbers(DistributionKind.Constant, ("value", c.Value)),
        ExpressionDistribution expression => new() { Type = DistributionKind.Expression, Text = expression.Text },
        UniformDistribution u => Numbers(DistributionKind.Uniform, ("min", u.Minimum), ("max", u.Maximum)),
        ExponentialDistribution { Location: 0 } e => Numbers(DistributionKind.Exponential, ("mean", e.Mean)),
        ExponentialDistribution e => Numbers(DistributionKind.Exponential, ("mean", e.Mean), ("location", e.Location)),
        TriangularDistribution t => Numbers(DistributionKind.Triangular, ("min", t.Minimum), ("mode", t.Mode), ("max", t.Maximum)),
        NormalDistribution n => Numbers(DistributionKind.Normal, ("mean", n.Mean), ("stdDev", n.StandardDeviation)),
        EmpiricalDistribution x => new()
        {
            Type = DistributionKind.Empirical,
            Points = x.Points.Select(point => new PointDocument(point.Value, point.Weight)).ToArray(),
            Interpolation = x.Interpolation switch
            {
                EmpiricalInterpolation.ToNext => DistributionDocumentConverter.ToNext,
                EmpiricalInterpolation.FromPrevious => DistributionDocumentConverter.FromPrevious,
                _ => null
            }
        },
        ParametricDistribution family => new()
        {
            Type = DistributionKind.Family,
            Family = family.Family,
            Numbers = DistributionFamilies.Info(family.Family).Parameters
                .Select((parameter, i) => new KeyValuePair<string, double>(parameter.Name, family.Parameters[i])).ToArray()
        },
        _ => throw new ArgumentException("Distribución sin representación en el formato.")
    };

    private static DistributionDocument Numbers(DistributionKind type, params (string Name, double Value)[] numbers) => new()
    {
        Type = type, Numbers = numbers.Select(number => new KeyValuePair<string, double>(number.Name, number.Value)).ToArray()
    };

    private static bool NeedsDistributionVersion(Distribution distribution) => distribution is ParametricDistribution
        or ExponentialDistribution { Location: not 0 } or EmpiricalDistribution { Interpolation: not EmpiricalInterpolation.None };

    /// <summary>Every distribution an element holds, wherever the format stores one.</summary>
    private static IEnumerable<Distribution> DistributionsOf(FlowNodeDefinition node)
    {
        switch (node)
        {
            case SourceNodeDefinition { Source: var source }:
                yield return source.ArrivalInterval;
                foreach (var attribute in source.Attributes ?? []) yield return attribute.Value;
                break;
            case ProcessorNodeDefinition { Processor: var machine }:
                yield return machine.ProcessingTime;
                foreach (var time in machine.TimesByType ?? []) yield return time.Time;
                if (machine.Breakdowns is { } breakdowns)
                {
                    yield return breakdowns.TimeBetweenFailures;
                    yield return breakdowns.RepairTime;
                }
                if (machine.Setup is { } setup) yield return setup.Time;
                break;
            case StorageNodeDefinition { Storage.MinimumStay: { } stay }:
                yield return stay;
                break;
            case AssignNodeDefinition { Assign: var assign }:
                foreach (var change in assign.Changes ?? []) yield return change.Value;
                break;
        }
    }

    private static Distribution ReadDistribution(DistributionDocument document, int version, string path)
    {
        if (version < 3)
        {
            if (!document.IsBareNumber)
                throw new ProjectFormatException($"En la versión {version} el tiempo es un número; las distribuciones requieren la versión 3.",
                    ProjectFormatError.InvalidProject, path);
            return new ConstantDistribution(document.Number("value"));
        }
        if (document.IsBareNumber)
            throw new ProjectFormatException("En la versión 3 el tiempo es un objeto con type, por ejemplo {\"type\":\"constant\",\"value\":4}.",
                ProjectFormatError.InvalidProject, path);
        if (document.Type is not { } type)
            throw new ProjectFormatException("La distribución necesita la propiedad type.", ProjectFormatError.InvalidProject, path);
        if (type == DistributionKind.Expression && version < ExpressionVersion) throw RequiresExpressions(path);
        var located = type == DistributionKind.Exponential && document.Present.Contains("location");
        var interpolated = type == DistributionKind.Empirical && document.Present.Contains("interpolation");
        if (version < DistributionVersion && (type == DistributionKind.Family || located || interpolated))
            throw new ProjectFormatException(
                "Las familias de distribuciones, la ubicación de la exponencial y las tablas continuas requieren la versión 11.",
                ProjectFormatError.InvalidProject, path);
        var expected = type switch
        {
            DistributionKind.Constant => new[] { "value" },
            DistributionKind.Uniform => ["min", "max"],
            DistributionKind.Exponential => located ? ["mean", "location"] : ["mean"],
            DistributionKind.Triangular => ["min", "mode", "max"],
            DistributionKind.Normal => ["mean", "stdDev"],
            DistributionKind.Expression => ["text"],
            DistributionKind.Family => DistributionFamilies.Info(document.Family!.Value).Parameters.Select(parameter => parameter.Name).ToArray(),
            _ => interpolated ? ["points", "interpolation"] : ["points"]
        };
        if (!document.Present.SetEquals(expected))
            throw new ProjectFormatException(
                $"Una distribución {DistributionDocumentConverter.Literal(document)} lleva exactamente: {string.Join(", ", expected)}.",
                ProjectFormatError.InvalidProject, path);
        return type switch
        {
            DistributionKind.Constant => new ConstantDistribution(document.Number("value")),
            DistributionKind.Uniform => new UniformDistribution(document.Number("min"), document.Number("max")),
            DistributionKind.Exponential => new ExponentialDistribution(document.Number("mean"))
            {
                Location = located ? document.Number("location") : 0
            },
            DistributionKind.Triangular => new TriangularDistribution(document.Number("min"), document.Number("mode"), document.Number("max")),
            DistributionKind.Normal => new NormalDistribution(document.Number("mean"), document.Number("stdDev")),
            DistributionKind.Expression => new ExpressionDistribution(document.Text!),
            DistributionKind.Family => new ParametricDistribution(document.Family!.Value, expected.Select(document.Number).ToArray()),
            _ => new EmpiricalDistribution(document.Points!.Select(point => new EmpiricalPoint(point.Value, point.Weight)).ToArray())
            {
                Interpolation = document.Interpolation switch
                {
                    DistributionDocumentConverter.ToNext => EmpiricalInterpolation.ToNext,
                    DistributionDocumentConverter.FromPrevious => EmpiricalInterpolation.FromPrevious,
                    _ => EmpiricalInterpolation.None
                }
            }
        };
    }

    private static ProjectFormatException InvalidNode(int index) => new(
        "La configuración del nodo no corresponde a su tipo.", ProjectFormatError.InvalidProject, $"$.nodes[{index}]");
}
