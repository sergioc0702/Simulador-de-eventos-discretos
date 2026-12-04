namespace Simulador.Model.Expressions;

public sealed record ElementLabel(string Name, double InitialValue);

public static class ExpressionValidation
{
    public static void ValidateLabels(FlowNodeDefinition node)
    {
        if (node.Labels.IsDefaultOrEmpty) return;
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var label in node.Labels)
        {
            if (label is null || !AttributeAssignment.IsName(label.Name) || ExpressionParser.IsReserved(label.Name))
                throw new ArgumentException("Escribe un nombre de etiqueta válido que empiece por una letra y no esté reservado.");
            if (!names.Add(label.Name))
                throw new ArgumentException($"La etiqueta «{label.Name}» se repite en «{node.Id}».");
            if (!double.IsFinite(label.InitialValue))
                throw new ArgumentException($"Escribe un valor finito para la etiqueta «{label.Name}».");
        }
    }

    public static void Validate(Expression expression, FlowNodeDefinition current,
        IReadOnlyDictionary<string, FlowNodeDefinition> nodes, IReadOnlySet<string> attributes)
    {
        switch (expression)
        {
            case ReferenceExpression { Owner: null, Name: "tiempo" }:
                return;
            case ReferenceExpression reference:
                ValidateReference(reference, current, nodes, attributes);
                return;
            case UnaryExpression unary:
                Validate(unary.Operand, current, nodes, attributes);
                return;
            case BinaryExpression binary:
                Validate(binary.Left, current, nodes, attributes);
                Validate(binary.Right, current, nodes, attributes);
                return;
            case CallExpression { Name: "contenido" or "salidas" } call:
                FindNode(((ReferenceExpression)call.Arguments[0]).Name, nodes);
                return;
            case CallExpression call:
                foreach (var argument in call.Arguments) Validate(argument, current, nodes, attributes);
                return;
        }
    }

    public static void ValidateReference(ReferenceExpression reference, FlowNodeDefinition current,
        IReadOnlyDictionary<string, FlowNodeDefinition> nodes, IReadOnlySet<string> attributes)
    {
        if (reference.Owner is null || IsPiece(reference.Owner))
        {
            if (reference.Owner is not null && IsType(reference.Name)) return;
            if (!attributes.Contains(reference.Name))
                throw new ArgumentException($"El atributo «{reference.Name}» no existe. Comprueba el nombre o declara el atributo.");
            return;
        }

        var node = IsCurrent(reference.Owner) ? current : FindNode(reference.Owner, nodes);
        if (node.Labels.IsDefaultOrEmpty || !node.Labels.Any(label => label.Name == reference.Name))
            throw new ArgumentException($"«{node.Id}» no tiene la etiqueta «{reference.Name}». Comprueba el nombre o agrega la etiqueta.");
    }

    private static FlowNodeDefinition FindNode(string id, IReadOnlyDictionary<string, FlowNodeDefinition> nodes) =>
        nodes.TryGetValue(id, out var node)
            ? node : throw new ArgumentException($"El elemento «{id}» no existe. Comprueba su identificador.");

    public static bool IsCurrent(string name) => name.Equals("esta", StringComparison.OrdinalIgnoreCase);
    public static bool IsPiece(string name) => name.Equals("pieza", StringComparison.OrdinalIgnoreCase);
    public static bool IsType(string name) => name.Equals("tipo", StringComparison.OrdinalIgnoreCase);
}
