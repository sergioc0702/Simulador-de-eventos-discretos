using Simulador.Model;

namespace Simulador.Application;

public enum MachinePreset { Simple, Assembly, Split, Stages, Pack, Unpack, Parallel, Batch, Inspection, Sorting }

public static class MachineCatalog
{
    public static (string Prefix, string Name, string Icon, string Help) Describe(MachinePreset preset) => preset switch
    {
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

    public static MachinePreset Of(ProcessorNodeDefinition node) => node switch
    {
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
            MachinePreset.Inspection => new(id, processor, new RoutingDefinition(RoutingRule.Weighted)) { Role = StationRole.Inspection },
            MachinePreset.Sorting => new(id, processor, new RoutingDefinition(RoutingRule.ByType)) { Role = StationRole.Sorting },
            _ => new(id, processor, RoutingDefinition.None)
        };
    }
}
