using Simulador.Application;
using Simulador.Model;

namespace Simulador.Infrastructure.Projects;

internal static class ProjectDocumentMapper
{
    internal const string Format = "simulador-project";
    internal const int Version = 2;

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
            Version = Version,
            Name = project.Name,
            Run = new RunDocument
            {
                Horizon = project.Run.Horizon,
                Seed = project.Run.Seed,
                MaxEventsAtSameTime = project.Run.MaxEventsAtSameTime,
                MaxTransfersAtSameTime = project.Run.MaxTransfersAtSameTime
            },
            Nodes = nodes,
            Layout = project.Network.Nodes.Where(node => project.Layout?.Positions.ContainsKey(node.Id) == true)
                .Select(node => new LayoutDocument
                {
                    NodeId = node.Id, X = project.Layout!.Positions[node.Id].X, Y = project.Layout.Positions[node.Id].Y
                }).ToArray()
        };
    }

    private static NodeDocument ToNode(FlowNodeDefinition node) => new()
    {
        Id = node.Id,
        Kind = node switch
        {
            SourceNodeDefinition => FlowNodeKind.Source,
            QueueNodeDefinition => FlowNodeKind.Queue,
            ProcessorNodeDefinition => FlowNodeKind.Processor,
            SinkNodeDefinition => FlowNodeKind.Sink,
            _ => throw new ArgumentException("Unsupported node definition.")
        },
        Source = node is SourceNodeDefinition source ? new SourceDocument
        {
            FirstArrivalTime = source.Source.FirstArrivalTime,
            ArrivalInterval = source.Source.ArrivalInterval,
            Count = source.Source.Count,
            Priority = source.Source.Priority
        } : null,
        Queue = node is QueueNodeDefinition queue ? new QueueDocument
        {
            Capacity = queue.Queue.Capacity,
            Discipline = queue.Queue.Discipline
        } : null,
        Processor = node is ProcessorNodeDefinition processor ? new ProcessorDocument
        {
            ProcessingTime = processor.Processor.ProcessingTime
        } : null,
        Routing = node is SinkNodeDefinition ? null : new RoutingDocument
        {
            Rule = node.Routing.Rule,
            Routes = node.Routing.Routes.Select(route => new RouteDocument
            {
                TargetId = route.TargetId,
                Weight = route.Weight
            }).ToArray()
        }
    };

    internal static SimulationProject FromDocument(ProjectDocument document, CancellationToken cancellationToken)
    {
        if (document.Format != Format)
            throw new ProjectFormatException("El archivo no es un proyecto de Simulador.", ProjectFormatError.InvalidProject, "$.format");
        if (document.Version is not (1 or 2))
            throw new ProjectFormatException($"Versión de proyecto no compatible: {document.Version}. Se admiten 1 y 2.",
                ProjectFormatError.UnsupportedVersion, "$.version");
        if ((document.Version == 1 && document.Layout is not null) || (document.Version == 2 && document.Layout is null))
            throw new ProjectFormatException("La distribución no corresponde a la versión del proyecto.", ProjectFormatError.InvalidProject, "$.layout");

        var nodes = new FlowNodeDefinition[document.Nodes.Length];
        for (var i = 0; i < nodes.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var node = document.Nodes[i];
            if (node is null) throw InvalidNode(i);
            var routing = ReadRouting(node.Routing, i);
            nodes[i] = node.Kind switch
            {
                FlowNodeKind.Source when node.Source is { } s && node.Queue is null && node.Processor is null && routing is not null =>
                    new SourceNodeDefinition(node.Id, new SourceDefinition(s.FirstArrivalTime, s.ArrivalInterval, s.Count, s.Priority), routing),
                FlowNodeKind.Queue when node.Queue is { } q && node.Source is null && node.Processor is null && routing is not null =>
                    new QueueNodeDefinition(node.Id, new QueueDefinition(q.Capacity, q.Discipline), routing),
                FlowNodeKind.Processor when node.Processor is { } p && node.Source is null && node.Queue is null && routing is not null =>
                    new ProcessorNodeDefinition(node.Id, new ProcessorDefinition(p.ProcessingTime), routing),
                FlowNodeKind.Sink when node.Source is null && node.Queue is null && node.Processor is null && routing is null =>
                    new SinkNodeDefinition(node.Id),
                _ => throw InvalidNode(i)
            };
        }
        ProjectLayout? layout = null;
        if (document.Layout is { } entries)
        {
            var positions = new List<KeyValuePair<string, NodePosition>>(entries.Length);
            for (var i = 0; i < entries.Length; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var entry = entries[i] ?? throw new ProjectFormatException("Posición inválida.", ProjectFormatError.InvalidProject, $"$.layout[{i}]");
                positions.Add(new(entry.NodeId, new(entry.X, entry.Y)));
            }
            layout = new ProjectLayout(positions);
        }
        return new SimulationProject(document.Name, new NetworkDefinition(nodes), new RunSettings(document.Run.Horizon,
            document.Run.Seed, document.Run.MaxEventsAtSameTime, document.Run.MaxTransfersAtSameTime), layout);
    }

    private static RoutingDefinition? ReadRouting(RoutingDocument? routing, int nodeIndex)
    {
        if (routing is null) return null;
        var routes = new RouteDefinition[routing.Routes.Length];
        for (var i = 0; i < routes.Length; i++)
        {
            var route = routing.Routes[i];
            if (route is null)
                throw new ProjectFormatException("Una ruta no puede ser null.", ProjectFormatError.InvalidProject,
                    $"$.nodes[{nodeIndex}].routing.routes[{i}]");
            routes[i] = new RouteDefinition(route.TargetId, route.Weight);
        }
        return new RoutingDefinition(routing.Rule, routes);
    }

    private static ProjectFormatException InvalidNode(int index) => new(
        "La configuración del nodo no corresponde a su tipo.", ProjectFormatError.InvalidProject, $"$.nodes[{index}]");
}
