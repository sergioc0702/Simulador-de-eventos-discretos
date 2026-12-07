using Simulador.Engine;
using Simulador.Model;
using Simulador.Model.Expressions;

namespace Simulador.Application.Execution;

/// <summary>
/// The measures of a project, checked and bound to the network. A measure reads one window (a replication
/// after the warm-up, or one interval of a series):
/// <list type="bullet">
/// <item><c>salidas_hora</c>, <c>terminadas</c>, <c>en_sistema</c>, <c>espera_media</c>, <c>permanencia_media</c>
/// and <c>tiempo</c> (seconds measured);</item>
/// <item><c>salidas(x)</c>, <c>contenido(x)</c> (mean), <c>utilizacion(x)</c> (0 to 1) and <c>hito(nombre)</c> (mean duration);</item>
/// <item><c>x.etiqueta</c> at the end of the window and <c>parametro.nombre</c>.</item>
/// </list>
/// A value that cannot be computed (a division by zero, a mean without parts) is NaN: that replication or
/// interval does not count.
/// </summary>
internal sealed class MeasureSet
{
    private delegate double Bound(WindowStatistics window, NetworkSnapshot end);

    private readonly Bound[] _measures;

    private MeasureSet(IReadOnlyList<ProjectMeasure> measures, Bound[] bound)
    {
        Measures = measures;
        _measures = bound;
    }

    public IReadOnlyList<ProjectMeasure> Measures { get; }

    /// <summary>The measures of <paramref name="project"/>, or null when it has none.</summary>
    public static MeasureSet? For(SimulationProject project) => project.Measures.Count == 0 ? null : Compile(project);

    /// <summary>Checks every measure; the message names the measure and what is wrong.</summary>
    public static void Validate(SimulationProject project) => _ = Compile(project);

    private static MeasureSet Compile(SimulationProject project)
    {
        if (project.Measures.Count > ProjectMeasure.MaxCount)
            throw new ArgumentException($"Un proyecto tiene como máximo {ProjectMeasure.MaxCount} medidas.");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var binder = new Binder(project.Network);
        var bound = new Bound[project.Measures.Count];
        for (var i = 0; i < bound.Length; i++)
        {
            var measure = project.Measures[i] ?? throw new ArgumentException("Las medidas no pueden ser nulas.");
            if (!AttributeAssignment.IsName(measure.Name) || ExpressionParser.IsReserved(measure.Name))
                throw new ArgumentException($"«{measure.Name}» no sirve como nombre de medida: empieza por una letra y usa letras, números o '_'.");
            if (!names.Add(measure.Name)) throw new ArgumentException($"Ya existe una medida llamada «{measure.Name}».");
            if (!Enum.IsDefined(measure.Goal)) throw new ArgumentException($"La medida «{measure.Name}» tiene un objetivo desconocido.");
            if (string.IsNullOrWhiteSpace(measure.Expression)) throw new ArgumentException($"Escribe la expresión de la medida «{measure.Name}».");
            try
            {
                bound[i] = binder.Bind(ExpressionParser.Parse(measure.Expression));
            }
            catch (Exception error) when (error is ArgumentException or FormatException)
            {
                throw new ArgumentException($"Medida «{measure.Name}»: {error.Message}", error);
            }
        }
        return new MeasureSet(project.Measures, bound);
    }

    /// <summary>Every measure on <paramref name="window"/>, whose last snapshot is <paramref name="end"/>.</summary>
    public IReadOnlyList<MeasureWindow> Evaluate(WindowStatistics window, NetworkSnapshot end)
    {
        var values = new MeasureWindow[_measures.Length];
        for (var i = 0; i < values.Length; i++)
            values[i] = new MeasureWindow(Measures[i].Name, Measures[i].Goal, Evaluate(i, window, end));
        return Array.AsReadOnly(values);
    }

    public double Evaluate(int index, WindowStatistics window, NetworkSnapshot end)
    {
        var value = _measures[index](window, end);
        return double.IsFinite(value) ? value : double.NaN;
    }

    /// <summary>Binds names to positions in the network once, so evaluating only reads arrays.</summary>
    private sealed class Binder(NetworkDefinition network)
    {
        private readonly Dictionary<string, int> _nodes = network.Nodes.Select((node, index) => (node.Id, index))
            .ToDictionary(pair => pair.Id, pair => pair.index, StringComparer.Ordinal);

        internal Bound Bind(Expression expression) => expression switch
        {
            TableExpression table => BindTable(table),
            NumberExpression number => (_, _) => number.Value,
            ReferenceExpression reference => BindReference(reference),
            UnaryExpression { Operator: UnaryOperator.Negate } unary => Negate(Bind(unary.Operand)),
            UnaryExpression unary => Not(Bind(unary.Operand)),
            BinaryExpression binary => BindBinary(binary.Operator, Bind(binary.Left), Bind(binary.Right)),
            CallExpression call => BindCall(call),
            _ => throw new ArgumentException("No se reconoce la expresión.")
        };

        private Bound BindTable(TableExpression expression)
        {
            var table = network.FindTable(expression.Name);
            var row = Bind(expression.Row);
            var column = Bind(expression.Column);
            return (window, end) => table.Read(row(window, end), column(window, end));
        }

        private static Bound Negate(Bound operand) => (window, end) => -operand(window, end);

        private static Bound Not(Bound operand) => (window, end) => operand(window, end) is var value && double.IsNaN(value) ? double.NaN : Boolean(value == 0);

        private Bound BindReference(ReferenceExpression reference)
        {
            if (reference.Owner is null) return Indicator(reference.Name);
            if (ExpressionValidation.IsParameter(reference.Owner))
            {
                var global = network.Globals.FirstOrDefault(item => string.Equals(item.Name, reference.Name, StringComparison.OrdinalIgnoreCase))
                    ?? throw new ArgumentException($"El parámetro «{reference.Name}» no existe. Crea en Parámetros un valor libre con ese nombre.");
                var value = global.Value;
                return (_, _) => value;
            }
            if (ExpressionValidation.IsPiece(reference.Owner) || ExpressionValidation.IsCurrent(reference.Owner))
                throw new ArgumentException($"una medida no tiene pieza ni elemento actual: escribe el identificador del elemento en lugar de «{reference.Owner}».");
            var index = Node(reference.Owner);
            var node = network.Nodes[index];
            if (node.Labels.IsDefaultOrEmpty || !node.Labels.Any(label => label.Name == reference.Name))
                throw new ArgumentException($"«{node.Id}» no tiene la etiqueta «{reference.Name}». Comprueba el nombre o agrega la etiqueta.");
            var name = reference.Name;
            return (_, end) => end.Nodes[index].Labels is { } labels && labels.TryGetValue(name, out var label) ? label : double.NaN;
        }

        private static Bound Indicator(string name) => name.ToLowerInvariant() switch
        {
            "tiempo" => (window, _) => window.Length,
            "salidas_hora" => (window, _) => window.ThroughputPerHour,
            "terminadas" => (window, _) => window.Completed,
            "en_sistema" => (window, _) => window.MeanWorkInProcess,
            "espera_media" => (window, _) => window.MeanWaitingTime,
            "permanencia_media" => (window, _) => window.MeanTimeInSystem,
            _ => throw new ArgumentException(
                $"«{name}» no es un indicador. Usa salidas_hora, terminadas, en_sistema, espera_media, permanencia_media o tiempo.")
        };

        private static Bound BindBinary(BinaryOperator operation, Bound left, Bound right) => operation switch
        {
            BinaryOperator.Add => (window, end) => left(window, end) + right(window, end),
            BinaryOperator.Subtract => (window, end) => left(window, end) - right(window, end),
            BinaryOperator.Multiply => (window, end) => left(window, end) * right(window, end),
            // A division by zero has no value: that replication does not count.
            BinaryOperator.Divide => (window, end) => right(window, end) is var divisor && divisor != 0 ? left(window, end) / divisor : double.NaN,
            _ => (window, end) => Compare(operation, left(window, end), right(window, end))
        };

        private static double Compare(BinaryOperator operation, double left, double right)
        {
            if (double.IsNaN(left) || double.IsNaN(right)) return double.NaN;
            return operation switch
            {
                BinaryOperator.Less => Boolean(left < right),
                BinaryOperator.LessOrEqual => Boolean(left <= right),
                BinaryOperator.Greater => Boolean(left > right),
                BinaryOperator.GreaterOrEqual => Boolean(left >= right),
                BinaryOperator.Equal => Boolean(left == right),
                BinaryOperator.NotEqual => Boolean(left != right),
                BinaryOperator.And => Boolean(left != 0 && right != 0),
                BinaryOperator.Or => Boolean(left != 0 || right != 0),
                _ => throw new InvalidOperationException("No se reconoce el operador.")
            };
        }

        private Bound BindCall(CallExpression call)
        {
            if (ExpressionParser.IsRandomFunction(call.Name))
                throw new ArgumentException($"'{call.Name}' es aleatoria: una medida solo usa lo que se midió.");
            switch (call.Name)
            {
                case "salidas" or "contenido" or "utilizacion":
                {
                    var id = ((ReferenceExpression)call.Arguments[0]).Name;
                    var index = Node(id);
                    if (call.Name == "salidas") return (window, _) => window.Nodes[index].Transferred;
                    if (call.Name == "contenido") return (window, _) => window.Nodes[index].MeanContent;
                    if (!NodeKinds.MeasuresUtilization(NodeKinds.Of(network.Nodes[index])))
                        throw new ArgumentException($"«{id}» no tiene utilización: usa una máquina, un grupo de operarios o vehículos, o un recurso.");
                    return (window, _) => window.Nodes[index].Utilization;
                }
                case "hito":
                {
                    var name = ((ReferenceExpression)call.Arguments[0]).Name;
                    var index = network.Milestones.Select((milestone, position) => (milestone.Name, position))
                        .FirstOrDefault(pair => string.Equals(pair.Name, name, StringComparison.OrdinalIgnoreCase), (Name: "", position: -1)).position;
                    if (index < 0) throw new ArgumentException($"El hito «{name}» no existe. Créalo en Medidas y hitos.");
                    return (window, _) => window.Milestones[index].MeanDuration;
                }
            }
            var first = Bind(call.Arguments[0]);
            var second = call.Arguments.Length >= 2 ? Bind(call.Arguments[1]) : null!;
            var third = call.Arguments.Length == 3 ? Bind(call.Arguments[2]) : null!;
            return call.Name switch
            {
                "si" => (window, end) => first(window, end) is var condition && double.IsNaN(condition)
                    ? double.NaN : condition != 0 ? second(window, end) : third(window, end),
                "min" => (window, end) => Math.Min(first(window, end), second(window, end)),
                "max" => (window, end) => Math.Max(first(window, end), second(window, end)),
                "abs" => (window, end) => Math.Abs(first(window, end)),
                "redondear" => (window, end) => Math.Round(first(window, end), MidpointRounding.AwayFromZero),
                _ => throw new ArgumentException($"la función '{call.Name}' no existe.")
            };
        }

        private int Node(string id) => _nodes.TryGetValue(id, out var index)
            ? index : throw new ArgumentException($"El elemento «{id}» no existe. Comprueba su identificador.");

        private static double Boolean(bool value) => value ? 1 : 0;
    }
}
