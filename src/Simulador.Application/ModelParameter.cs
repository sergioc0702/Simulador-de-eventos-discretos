using Simulador.Model;

namespace Simulador.Application;

public enum ModelParameterField { OperatorCount, ConveyorSpeed, ProcessingTime }

/// <summary>A name for a numeric property whose value lives on its element.</summary>
public sealed record ModelParameter(string Name, string NodeId, ModelParameterField Field)
{
    public string? Group { get; init; }
    public string? Description { get; init; }

    public static ModelParameterField? FieldFor(FlowNodeDefinition node) => node switch
    {
        OperatorPoolNodeDefinition => ModelParameterField.OperatorCount,
        ConveyorNodeDefinition => ModelParameterField.ConveyorSpeed,
        ProcessorNodeDefinition { Processor.ProcessingTime: ConstantDistribution } => ModelParameterField.ProcessingTime,
        _ => null
    };

    public static string FieldLabel(ModelParameterField field) => field switch
    {
        ModelParameterField.OperatorCount => "Cantidad de operarios",
        ModelParameterField.ConveyorSpeed => "Velocidad de cinta (m/s)",
        ModelParameterField.ProcessingTime => "Tiempo base de proceso (s)",
        _ => throw new ArgumentOutOfRangeException(nameof(field))
    };

    public static string Unit(ModelParameterField field) => field switch
    {
        ModelParameterField.OperatorCount => "operarios",
        ModelParameterField.ConveyorSpeed => "m/s",
        ModelParameterField.ProcessingTime => "s/pieza",
        _ => throw new ArgumentOutOfRangeException(nameof(field))
    };

    public double Read(FlowNodeDefinition node) => (Field, node) switch
    {
        (ModelParameterField.OperatorCount, OperatorPoolNodeDefinition group) => group.Pool.Count,
        (ModelParameterField.ConveyorSpeed, ConveyorNodeDefinition belt) => belt.Conveyor.Speed,
        (ModelParameterField.ProcessingTime, ProcessorNodeDefinition { Processor.ProcessingTime: ConstantDistribution time }) => time.Value,
        (ModelParameterField.ProcessingTime, ProcessorNodeDefinition) =>
            throw new ArgumentException($"«{Name}» requiere un tiempo de proceso constante. Quita el parámetro para cambiar la distribución."),
        _ => throw new ArgumentException($"El parámetro «{Name}» no corresponde a una propiedad disponible en «{NodeId}».")
    };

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
            _ => throw new InvalidOperationException()
        };
    }

    internal void ValidateValue(FlowNodeDefinition node, double value)
    {
        _ = Read(node);
        if (!double.IsFinite(value) || value < 0)
            throw new ArgumentException($"«{Name}»: escribe un número finito mayor o igual a cero.");
        if (Field == ModelParameterField.OperatorCount &&
            (value is < 1 or > OperatorPoolDefinition.MaxCount || value != Math.Truncate(value)))
            throw new ArgumentException($"«{Name}»: escribe un entero entre 1 y {OperatorPoolDefinition.MaxCount}.");
        if (Field == ModelParameterField.ConveyorSpeed && node is ConveyorNodeDefinition belt &&
            (value <= 0 || !double.IsFinite(belt.Conveyor.Length / value)))
            throw new ArgumentException($"«{Name}»: la velocidad debe ser positiva y el tiempo de recorrido finito.");
    }

    internal void ValidateName()
    {
        if (string.IsNullOrWhiteSpace(Name) || Name != Name.Trim() || Name.Any(char.IsControl))
            throw new ArgumentException("Escribe un nombre para el parámetro, sin espacios al inicio o al final ni caracteres de control.");
    }
}
