using Simulador.Model;

namespace Simulador.Application;

public enum ModelParameterField
{
    OperatorCount, ConveyorSpeed, ProcessingTime, QueueCapacity, MachineCapacity, TransporterCount, ArrivalMean,
    /// <summary>A free value of the model (<see cref="NetworkDefinition.Globals"/>) that expressions read.</summary>
    Value
}

/// <summary>
/// A name for a number of the model. Element properties live on their element (<see cref="NodeId"/>); a free
/// value lives in <see cref="NetworkDefinition.Globals"/> under <see cref="NodeId"/>, which is then the parameter name.
/// </summary>
public sealed record ModelParameter(string Name, string NodeId, ModelParameterField Field)
{
    public string? Group { get; init; }
    public string? Description { get; init; }

    /// <summary>A free value read in expressions as <c>parametro.nombre</c>.</summary>
    public bool IsFree => Field == ModelParameterField.Value;

    /// <summary>The parameter changes a property of the element <paramref name="nodeId"/>.</summary>
    public bool Controls(string nodeId) => !IsFree && NodeId == nodeId;

    public static ModelParameter Free(string name) => new(name, name, ModelParameterField.Value);

    /// <summary>The first property <paramref name="node"/> offers, or null.</summary>
    public static ModelParameterField? FieldFor(FlowNodeDefinition node) => FieldsFor(node).Cast<ModelParameterField?>().FirstOrDefault();

    /// <summary>The properties of <paramref name="node"/> a parameter may control, in display order.</summary>
    public static IReadOnlyList<ModelParameterField> FieldsFor(FlowNodeDefinition node)
    {
        var fields = new List<ModelParameterField>();
        switch (node)
        {
            case OperatorPoolNodeDefinition:
                fields.Add(ModelParameterField.OperatorCount);
                break;
            case ConveyorNodeDefinition:
                fields.Add(ModelParameterField.ConveyorSpeed);
                break;
            case ProcessorNodeDefinition { Processor: var machine }:
                if (machine.ProcessingTime is ConstantDistribution) fields.Add(ModelParameterField.ProcessingTime);
                if (machine.Batch is null && machine.Assembly is null && machine.Split is null) fields.Add(ModelParameterField.MachineCapacity);
                break;
            case QueueNodeDefinition { Queue.Capacity: not null }:
                fields.Add(ModelParameterField.QueueCapacity);
                break;
            case TransporterPoolNodeDefinition:
                fields.Add(ModelParameterField.TransporterCount);
                break;
            case SourceNodeDefinition { Source: var source } when source.Schedule is null && source.Table is null && source.TableName is null &&
                source.ArrivalInterval is ConstantDistribution or ExponentialDistribution { Location: 0 }:
                fields.Add(ModelParameterField.ArrivalMean);
                break;
        }
        return fields;
    }

    public static string FieldLabel(ModelParameterField field) => field switch
    {
        ModelParameterField.OperatorCount => "Cantidad de operarios",
        ModelParameterField.ConveyorSpeed => "Velocidad de cinta (m/s)",
        ModelParameterField.ProcessingTime => "Tiempo base de proceso (s)",
        ModelParameterField.QueueCapacity => "Capacidad de la cola",
        ModelParameterField.MachineCapacity => "Puestos de la máquina",
        ModelParameterField.TransporterCount => "Cantidad de vehículos",
        ModelParameterField.ArrivalMean => "Intervalo medio de llegada (s)",
        ModelParameterField.Value => "Valor libre",
        _ => throw new ArgumentOutOfRangeException(nameof(field))
    };

    public static string Unit(ModelParameterField field) => field switch
    {
        ModelParameterField.OperatorCount => "operarios",
        ModelParameterField.ConveyorSpeed => "m/s",
        ModelParameterField.ProcessingTime => "s/pieza",
        ModelParameterField.QueueCapacity => "piezas",
        ModelParameterField.MachineCapacity => "piezas a la vez",
        ModelParameterField.TransporterCount => "vehículos",
        ModelParameterField.ArrivalMean => "s",
        ModelParameterField.Value => "",
        _ => throw new ArgumentOutOfRangeException(nameof(field))
    };

    /// <summary>Whether the value must be a whole number.</summary>
    public static bool IsWhole(ModelParameterField field) => field is ModelParameterField.OperatorCount or
        ModelParameterField.QueueCapacity or ModelParameterField.MachineCapacity or ModelParameterField.TransporterCount;

    public double Read(NetworkDefinition network)
    {
        if (!IsFree) return Read(FindNode(network));
        return network.Globals.FirstOrDefault(global => string.Equals(global.Name, NodeId, StringComparison.OrdinalIgnoreCase))?.Value
            ?? throw new ArgumentException($"No se encontró el valor libre «{NodeId}».");
    }

    public double Read(FlowNodeDefinition node) => (Field, node) switch
    {
        (ModelParameterField.OperatorCount, OperatorPoolNodeDefinition group) => group.Pool.Count,
        (ModelParameterField.ConveyorSpeed, ConveyorNodeDefinition belt) => belt.Conveyor.Speed,
        (ModelParameterField.ProcessingTime, ProcessorNodeDefinition { Processor.ProcessingTime: ConstantDistribution time }) => time.Value,
        (ModelParameterField.ProcessingTime, ProcessorNodeDefinition) =>
            throw new ArgumentException($"«{Name}» requiere un tiempo de proceso constante. Quita el parámetro para cambiar la distribución."),
        (ModelParameterField.MachineCapacity, ProcessorNodeDefinition { Processor: { Batch: null, Assembly: null, Split: null } machine }) => machine.Capacity,
        (ModelParameterField.MachineCapacity, ProcessorNodeDefinition) =>
            throw new ArgumentException($"«{Name}» controla los puestos de la máquina: quita el parámetro antes de usar lotes, ensamblaje o separación."),
        (ModelParameterField.QueueCapacity, QueueNodeDefinition { Queue.Capacity: { } capacity }) => capacity,
        (ModelParameterField.QueueCapacity, QueueNodeDefinition) =>
            throw new ArgumentException($"«{Name}» controla la capacidad de la cola: quita el parámetro para dejarla sin límite."),
        (ModelParameterField.TransporterCount, TransporterPoolNodeDefinition fleet) => fleet.Fleet.Count,
        (ModelParameterField.ArrivalMean, SourceNodeDefinition { Source: { Schedule: null, Table: null, TableName: null } source })
            when source.ArrivalInterval is ConstantDistribution or ExponentialDistribution { Location: 0 } => source.ArrivalInterval switch
            {
                ConstantDistribution constant => constant.Value,
                _ => ((ExponentialDistribution)source.ArrivalInterval).Mean
            },
        (ModelParameterField.ArrivalMean, SourceNodeDefinition) =>
            throw new ArgumentException($"«{Name}» requiere llegadas con intervalo constante o exponencial sin ubicación, sin horario ni tabla."),
        _ => throw new ArgumentException($"El parámetro «{Name}» no corresponde a una propiedad disponible en «{NodeId}».")
    };

    /// <summary>The network with this parameter set to <paramref name="value"/>.</summary>
    internal NetworkDefinition WithValue(NetworkDefinition network, double value)
    {
        ValidateValue(network, value);
        if (IsFree)
            return network.WithGlobals(network.Globals.Select(global => string.Equals(global.Name, NodeId, StringComparison.OrdinalIgnoreCase)
                ? global with { Value = value } : global));
        var node = FindNode(network);
        var replacement = WithValue(node, value);
        return network.WithNodes(network.Nodes.Select(item => ReferenceEquals(item, node) ? replacement : item));
    }

    internal FlowNodeDefinition WithValue(FlowNodeDefinition node, double value)
    {
        ValidateValue(node, value);
        return (Field, node) switch
        {
            (ModelParameterField.OperatorCount, OperatorPoolNodeDefinition group) =>
                group with { Pool = group.Pool with { Count = (int)value } },
            (ModelParameterField.ConveyorSpeed, ConveyorNodeDefinition belt) =>
                belt with { Conveyor = belt.Conveyor with { Speed = value } },
            (ModelParameterField.ProcessingTime, ProcessorNodeDefinition machine) =>
                machine with { Processor = machine.Processor with { ProcessingTime = new ConstantDistribution(value) } },
            (ModelParameterField.MachineCapacity, ProcessorNodeDefinition machine) =>
                machine with { Processor = machine.Processor with { Capacity = (int)value } },
            (ModelParameterField.QueueCapacity, QueueNodeDefinition queue) =>
                queue with { Queue = queue.Queue with { Capacity = (int)value } },
            (ModelParameterField.TransporterCount, TransporterPoolNodeDefinition fleet) =>
                fleet with { Fleet = fleet.Fleet with { Count = (int)value } },
            (ModelParameterField.ArrivalMean, SourceNodeDefinition source) => source with
            {
                Source = source.Source with
                {
                    ArrivalInterval = source.Source.ArrivalInterval is ExponentialDistribution exponential
                        ? exponential with { Mean = value } : new ConstantDistribution(value)
                }
            },
            _ => throw new InvalidOperationException()
        };
    }

    internal void ValidateValue(NetworkDefinition network, double value)
    {
        if (IsFree)
        {
            _ = Read(network);
            if (!double.IsFinite(value)) throw new ArgumentException($"«{Name}»: escribe un número finito.");
            return;
        }
        ValidateValue(FindNode(network), value);
    }

    internal void ValidateValue(FlowNodeDefinition node, double value)
    {
        _ = Read(node);
        if (!double.IsFinite(value) || value < 0)
            throw new ArgumentException($"«{Name}»: escribe un número finito mayor o igual a cero.");
        var maximum = Field switch
        {
            ModelParameterField.OperatorCount => OperatorPoolDefinition.MaxCount,
            ModelParameterField.MachineCapacity => ProcessorDefinition.MaxCapacity,
            ModelParameterField.TransporterCount => TransporterPoolDefinition.MaxCount,
            ModelParameterField.QueueCapacity => int.MaxValue,
            _ => 0
        };
        if (IsWhole(Field) && (value < 1 || value > maximum || value != Math.Truncate(value)))
            throw new ArgumentException($"«{Name}»: escribe un entero entre 1 y {maximum}.");
        if (Field == ModelParameterField.ConveyorSpeed && node is ConveyorNodeDefinition belt &&
            (value <= 0 || !double.IsFinite(belt.Conveyor.Length / value)))
            throw new ArgumentException($"«{Name}»: la velocidad debe ser positiva y el tiempo de recorrido finito.");
        if (Field == ModelParameterField.ArrivalMean && value <= 0)
            throw new ArgumentException($"«{Name}»: el intervalo entre llegadas debe ser mayor que cero.");
    }

    internal void ValidateName()
    {
        if (string.IsNullOrWhiteSpace(Name) || Name != Name.Trim() || Name.Any(char.IsControl))
            throw new ArgumentException("Escribe un nombre para el parámetro, sin espacios al inicio o al final ni caracteres de control.");
        if (IsFree) GlobalValue.ValidateName(Name);
    }

    private FlowNodeDefinition FindNode(NetworkDefinition network) =>
        network.Nodes.FirstOrDefault(node => node.Id == NodeId)
        ?? throw new ArgumentException($"No se encontró el elemento del parámetro «{Name}».");
}
