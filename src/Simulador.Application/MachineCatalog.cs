using Simulador.Model;

namespace Simulador.Application;

public enum MachinePreset { Simple, Assembly, Split, Stages, Pack, Unpack, Parallel, Batch, Inspection, Sorting, Robot, Crane, Elevator }

public static class MachineCatalog
{
    public static (string Prefix, string Name, string Icon, string Help) Describe(MachinePreset preset) => preset switch
    {
        MachinePreset.Robot => ("robot", "Robot industrial", "⟳", "Recoge, gira y deposita una pieza por ciclo. Incluye el retorno de la pinza en la recogida."),
        MachinePreset.Crane => ("grua", "Puente grúa", "↔", "Iza, traslada y baja una carga por ciclo. Incluye el retorno del carro en el izado."),
        MachinePreset.Elevator => ("elevador", "Elevador", "↕", "Carga, eleva y descarga una pieza por ciclo. Incluye el retorno de la cabina en la carga."),
        MachinePreset.Assembly => ("ensamble", "Ensambladora", "⊕", "Consume la receta por tipo y crea un producto nuevo."),
        MachinePreset.Split => ("separacion", "Separadora", "÷", "Divide una pieza en varias. Sin tipo de salida conserva la original."),
        MachinePreset.Stages => ("multietapa", "Multiprocesador", "≡", "Procesa una pieza en etapas consecutivas. Configura primero el tiempo base."),
        MachinePreset.Pack => ("empaque", "Empacadora", "▣", "Incluye una caja vacía en la receta y usa su tipo como resultado."),
        MachinePreset.Unpack => ("desempaque", "Desempacadora", "□", "Libera la carga original y después la caja. Usa rutas por tipo para devolverla."),
        MachinePreset.Parallel => ("paralela", "Procesador paralelo", "Ⅱ", "Cada puesto procesa una pieza independiente."),
        MachinePreset.Batch => ("lote", "Procesador por lotes", "▦", "El lote comparte el ciclo. Configura cantidad y espera máxima."),
        MachinePreset.Inspection => ("calidad", "Inspector de calidad", "✓", "Conecta aprobación, rechazo y reproceso en ese orden. Ajusta sus pesos en las salidas."),
        MachinePreset.Sorting => ("clasificador", "Clasificador", "⇄", "Conecta destinos por tipo. El último recibe los tipos restantes."),
        _ => ("maquina", "Máquina", "⚙", "Procesa una pieza por puesto. Configura tiempos, recursos y turnos.")
    };

    public static string FirstPhase(StationRole? role) => role switch
    {
        StationRole.Robot => "Recogida",
        StationRole.Crane => "Izado",
        StationRole.Elevator => "Carga",
        _ => "Tiempo de proceso"
    };

    public static MachinePreset Of(ProcessorNodeDefinition node) => node switch
    {
        { Role: StationRole.Robot } => MachinePreset.Robot,
        { Role: StationRole.Crane } => MachinePreset.Crane,
        { Role: StationRole.Elevator } => MachinePreset.Elevator,
        { Processor.Assembly.PackIntoContainer: true } => MachinePreset.Pack,
        { Processor.Assembly: not null } => MachinePreset.Assembly,
        { Processor.Split.UnpackContainer: true } => MachinePreset.Unpack,
        { Processor.Split: not null } => MachinePreset.Split,
        { Processor.Batch: not null } => MachinePreset.Batch,
        { Processor.Capacity: > 1 } => MachinePreset.Parallel,
        { Role: StationRole.Inspection } => MachinePreset.Inspection,
        { Role: StationRole.Sorting } => MachinePreset.Sorting,
        { Processor.Stages.Count: > 0 } => MachinePreset.Stages,
        _ => MachinePreset.Simple
    };

    public static string Name(FlowNodeDefinition node) => node is ProcessorNodeDefinition machine
        ? Describe(Of(machine)).Name : NodeKinds.Name(NodeKinds.Of(node));

    internal static ProcessorNodeDefinition Create(string id, MachinePreset preset)
    {
        ProcessorNodeDefinition Handling(StationRole role, double pick, string travel, double duration, string release) =>
            new(id, new ProcessorDefinition(pick)
            {
                Stages = [new ProcessingStage(travel, duration), new ProcessingStage(release, pick)]
            }, RoutingDefinition.None) { Role = role };

        var settings = new ProcessorDefinition(preset == MachinePreset.Sorting ? 0 : 4);
        var processor = preset switch
        {
            MachinePreset.Assembly => settings with { Assembly = new AssemblyDefinition(3, new PartCount(1, 1), new PartCount(2, 1)) },
            MachinePreset.Pack => settings with { Assembly = new AssemblyDefinition(2, new PartCount(2, 1), new PartCount(1, 2)) { PackIntoContainer = true } },
            MachinePreset.Split => settings with { Split = new SplitDefinition(2) },
            MachinePreset.Unpack => settings with { Split = new SplitDefinition(1) { UnpackContainer = true } },
            MachinePreset.Stages => settings with { Stages = [new ProcessingStage("Acabado", 2)] },
            MachinePreset.Batch => settings with { Batch = new BatchDefinition(2) },
            MachinePreset.Parallel => settings with { Capacity = 2 },
            _ => settings
        };
        return preset switch
        {
            MachinePreset.Robot => Handling(StationRole.Robot, 1, "Giro", 2, "Depósito"),
            MachinePreset.Crane => Handling(StationRole.Crane, 2, "Traslado", 6, "Descenso"),
            MachinePreset.Elevator => Handling(StationRole.Elevator, 2, "Elevación", 4, "Descarga"),
            MachinePreset.Inspection => new(id, processor, new RoutingDefinition(RoutingRule.Weighted)) { Role = StationRole.Inspection },
            MachinePreset.Sorting => new(id, processor, new RoutingDefinition(RoutingRule.ByType)) { Role = StationRole.Sorting },
            _ => new(id, processor, RoutingDefinition.None)
        };
    }
}
