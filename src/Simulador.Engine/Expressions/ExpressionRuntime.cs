using System.Globalization;
using Simulador.Engine.Flow;
using Simulador.Engine.Randomness;
using Simulador.Model;
using Simulador.Model.Expressions;

namespace Simulador.Engine.Expressions;

internal delegate double BoundExpression(in FlowEntity entity);

internal sealed class ExpressionRuntime(NetworkRun run, NodeState node, bool observeOutputs = false)
{
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");
    private RandomStream _random = new(StreamSeed.Derive(run.Seed, node.Id, StreamPurpose.Expression));

    internal BoundExpression Compile(ExpressionDefinition definition) => Bind(ExpressionParser.Parse(definition.Text));

    internal double Evaluate(BoundExpression expression, in FlowEntity entity, string context)
    {
        try
        {
            return Finite(expression(entity));
        }
        catch (ArithmeticException error)
        {
            throw Fault(context, error.Message, error);
        }
    }

    internal InvalidOperationException Fault(string context, string message, Exception? inner = null) =>
        new($"{node.Id}, {context}, a los {run.Now.ToString("G", Spanish)} s: {message}", inner);

    internal BoundExpression Bind(Expression expression) => expression switch
    {
        TableExpression table => BindTable(table),
        NumberExpression number => (in FlowEntity _) => number.Value,
        ReferenceExpression reference => BindReference(reference),
        UnaryExpression unary => BindUnary(unary),
        BinaryExpression binary => BindBinary(binary),
        CallExpression call => BindCall(call),
        _ => throw new InvalidOperationException("No se reconoce la expresión.")
    };

    private BoundExpression BindTable(TableExpression expression)
    {
        var table = run.Definition.FindTable(expression.Name);
        var row = Bind(expression.Row);
        var column = Bind(expression.Column);
        return (in FlowEntity entity) => Finite(table.Read(row(entity), column(entity)));
    }

    private BoundExpression BindReference(ReferenceExpression reference)
    {
        if (reference.Owner is null && reference.Name == "tiempo") return (in FlowEntity _) => run.Now;
        if (reference.Owner is { } parameter && ExpressionValidation.IsParameter(parameter))
        {
            var value = run.GlobalValue(reference.Name);
            return (in FlowEntity _) => value;
        }
        if (reference.Owner is null || ExpressionValidation.IsPiece(reference.Owner))
        {
            if (reference.IsPieceType)
                return (in FlowEntity entity) => entity.Type;
            var attribute = run.AttributeSlot(reference.Name);
            return (in FlowEntity entity) => Finite(entity.Attribute(attribute));
        }
        var owner = ResolveNode(reference.Owner);
        var index = owner.LabelIndex(reference.Name);
        return (in FlowEntity _) => owner.Label(index);
    }

    internal NodeState ResolveNode(string owner) =>
        ExpressionValidation.IsCurrent(owner) ? node : run.ExpressionNode(owner);

    private BoundExpression BindUnary(UnaryExpression expression)
    {
        var operand = Bind(expression.Operand);
        return expression.Operator == UnaryOperator.Negate
            ? (in FlowEntity entity) => -operand(entity)
            : (in FlowEntity entity) => Boolean(operand(entity) == 0);
    }

    private BoundExpression BindBinary(BinaryExpression expression)
    {
        var left = Bind(expression.Left);
        var right = Bind(expression.Right);
        return expression.Operator switch
        {
            BinaryOperator.And => (in FlowEntity entity) => Boolean(left(entity) != 0 && right(entity) != 0),
            BinaryOperator.Or => (in FlowEntity entity) => Boolean(left(entity) != 0 || right(entity) != 0),
            _ => (in FlowEntity entity) => Calculate(expression.Operator, left(entity), right(entity))
        };
    }

    private static double Calculate(BinaryOperator operation, double left, double right) => operation switch
    {
        BinaryOperator.Add => Finite(left + right),
        BinaryOperator.Subtract => Finite(left - right),
        BinaryOperator.Multiply => Finite(left * right),
        BinaryOperator.Divide => right != 0 ? Finite(left / right) : throw new ArithmeticException("división entre cero."),
        BinaryOperator.Less => Boolean(left < right),
        BinaryOperator.LessOrEqual => Boolean(left <= right),
        BinaryOperator.Greater => Boolean(left > right),
        BinaryOperator.GreaterOrEqual => Boolean(left >= right),
        BinaryOperator.Equal => Boolean(left == right),
        BinaryOperator.NotEqual => Boolean(left != right),
        _ => throw new InvalidOperationException("No se reconoce el operador.")
    };

    private BoundExpression BindCall(CallExpression call)
    {
        if (DistributionFamilies.TryFromFunction(call.Name, out var family)) return BindDistribution(call, family);
        if (call.Name is "contenido" or "salidas")
        {
            var observed = run.ExpressionNode(((ReferenceExpression)call.Arguments[0]).Name);
            if (call.Name == "contenido") return (in FlowEntity _) => observed.Content;
            return observeOutputs ? (in FlowEntity _) => observed.DiagnosticOutputCount : (in FlowEntity _) => observed.OutputCount;
        }
        var first = Bind(call.Arguments[0]);
        var second = call.Arguments.Length >= 2 ? Bind(call.Arguments[1]) : null!;
        var third = call.Arguments.Length == 3 ? Bind(call.Arguments[2]) : null!;
        return call.Name switch
        {
            "si" => (in FlowEntity entity) => first(entity) != 0 ? second(entity) : third(entity),
            "min" => (in FlowEntity entity) => Math.Min(first(entity), second(entity)),
            "max" => (in FlowEntity entity) => Math.Max(first(entity), second(entity)),
            "abs" => (in FlowEntity entity) => Math.Abs(first(entity)),
            "redondear" => (in FlowEntity entity) => Math.Round(first(entity), MidpointRounding.AwayFromZero),
            "uniforme" => (in FlowEntity entity) => Uniform(first(entity), second(entity)),
            "exponencial" when call.Arguments.Length == 2 => (in FlowEntity entity) => Finite(first(entity) + Exponential(second(entity))),
            "exponencial" => (in FlowEntity entity) => Exponential(first(entity)),
            "normal" => (in FlowEntity entity) => Normal(first(entity), second(entity)),
            "triangular" => (in FlowEntity entity) => Triangular(first(entity), second(entity), third(entity)),
            _ => throw new InvalidOperationException("No se reconoce la función.")
        };
    }

    /// <summary>
    /// A family drawn as written: unlike a time, negative values are kept. Parameters computed from the
    /// piece are checked at every call and a wrong one faults the run with the family's own message.
    /// </summary>
    private BoundExpression BindDistribution(CallExpression call, DistributionFamily family)
    {
        var arguments = call.Arguments.Select(Bind).ToArray();
        var function = DistributionFamilies.Info(family).Function;
        return (in FlowEntity entity) =>
        {
            Span<double> values = stackalloc double[4];
            for (var i = 0; i < arguments.Length; i++) values[i] = arguments[i](entity);
            var parameters = values[..arguments.Length];
            if (DistributionFamilies.Problem(family, parameters, forTimes: false) is { } problem)
                throw new ArithmeticException($"{function}: {problem}");
            return Finite(FamilySampler.Draw(family, parameters, ref _random));
        };
    }

    private double Uniform(double minimum, double maximum)
    {
        if (minimum > maximum) throw new ArithmeticException("uniforme requiere mínimo ≤ máximo.");
        return Interpolate(minimum, maximum, _random.NextDouble());
    }

    private double Exponential(double mean)
    {
        if (mean <= 0) throw new ArithmeticException("exponencial requiere una media positiva.");
        return Finite(-mean * Math.Log(1 - _random.NextDouble()));
    }

    private double Normal(double mean, double deviation)
    {
        if (deviation < 0) throw new ArithmeticException("normal requiere una desviación no negativa.");
        if (deviation == 0) return mean;
        var radius = Math.Sqrt(-2 * Math.Log(1 - _random.NextDouble()));
        var angle = 2 * Math.PI * _random.NextDouble();
        return Finite(mean + deviation * radius * Math.Cos(angle));
    }

    private double Triangular(double minimum, double mode, double maximum)
    {
        if (minimum > mode || mode > maximum) throw new ArithmeticException("triangular requiere mínimo ≤ moda ≤ máximo.");
        if (minimum == maximum) return minimum;
        var split = (mode / 2 - minimum / 2) / (maximum / 2 - minimum / 2);
        var sample = _random.NextDouble();
        return sample < split
            ? Interpolate(minimum, maximum, Math.Sqrt(sample * split))
            : Interpolate(minimum, maximum, 1 - Math.Sqrt((1 - sample) * (1 - split)));
    }

    private static double Interpolate(double minimum, double maximum, double fraction) =>
        Finite(minimum * (1 - fraction) + maximum * fraction);

    private static double Boolean(bool value) => value ? 1 : 0;
    private static double Finite(double value) => double.IsFinite(value)
        ? value : throw new ArithmeticException("el resultado debe ser un número finito.");
}
