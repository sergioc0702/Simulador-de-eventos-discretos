namespace Simulador.Model.Expressions;

/// <summary>Read-only conditions evaluated between events of an observed run.</summary>
public static class DiagnosticExpression
{
    public static Expression Parse(string text, NetworkDefinition network, string? elementId)
    {
        Expression expression;
        try { expression = ExpressionParser.Parse(text); }
        catch (ExpressionException error) { throw new ArgumentException($"Condición de parada. {error.Message}", error); }

        ValidateReads(expression, elementId is not null);
        var nodes = network.Nodes.ToDictionary(node => node.Id, StringComparer.Ordinal);
        var context = elementId is null ? network.Nodes.FirstOrDefault()
            : ExpressionValidation.FindNode(elementId, nodes);
        if (context is null) throw new ArgumentException("Agrega un elemento antes de configurar una condición de parada.");
        ExpressionValidation.Validate(expression, context, nodes, new HashSet<string>(), network.GlobalNames, network.Tables);
        return expression;
    }

    public static void ValidateReads(Expression expression, bool hasElement)
    {
        switch (expression)
        {
            case ReferenceExpression { Owner: null, Name: "tiempo" }:
                return;
            case ReferenceExpression reference when reference.Owner is null || ExpressionValidation.IsPiece(reference.Owner):
                throw new ArgumentException("La condición de parada se evalúa entre eventos. Usa el reloj o el estado del modelo en vez de atributos de pieza.");
            case ReferenceExpression { Owner: { } owner } when ExpressionValidation.IsCurrent(owner) && !hasElement:
                throw new ArgumentException("Para leer una etiqueta con «esta», elige un elemento para el punto de parada.");
            case TableExpression table:
                ValidateReads(table.Row, hasElement);
                ValidateReads(table.Column, hasElement);
                break;
            case UnaryExpression unary:
                ValidateReads(unary.Operand, hasElement);
                break;
            case BinaryExpression binary:
                ValidateReads(binary.Left, hasElement);
                ValidateReads(binary.Right, hasElement);
                break;
            case CallExpression call when ExpressionParser.IsRandomFunction(call.Name):
                throw new ArgumentException("La condición de parada no admite funciones de azar. Escribe una condición que lea el estado del modelo.");
            case CallExpression { Name: "hito" or "utilizacion" } call:
                throw new ArgumentException($"«{call.Name}» se usa en las medidas del proyecto. Usa «contenido» o «salidas» en el punto de parada.");
            case CallExpression { Name: "contenido" or "salidas" }:
                break;
            case CallExpression call:
                foreach (var argument in call.Arguments) ValidateReads(argument, hasElement);
                break;
        }
    }
}
