using System.Collections.Immutable;
using System.Globalization;

namespace Simulador.Model.Expressions;

public static class ExpressionParser
{
    private static readonly Dictionary<string, int> Arities = new(StringComparer.OrdinalIgnoreCase)
    {
        ["min"] = 2, ["max"] = 2, ["abs"] = 1, ["redondear"] = 1, ["si"] = 3,
        ["uniforme"] = 2, ["exponencial"] = 1, ["normal"] = 2, ["triangular"] = 3,
        ["contenido"] = 1, ["salidas"] = 1, ["utilizacion"] = 1, ["hito"] = 1
    };

    /// <summary>
    /// Functions that draw random numbers: the four originals and every family of
    /// <see cref="DistributionFamilies"/>. The family names are not reserved words, so attributes and labels
    /// named like them in older projects keep working: a name is a call only when '(' follows it.
    /// </summary>
    public static bool IsRandomFunction(string function) =>
        function.ToLowerInvariant() is "uniforme" or "exponencial" or "normal" or "triangular" ||
        DistributionFamilies.TryFromFunction(function, out _);

    /// <summary>Functions whose argument is a name (an element or a milestone), not an expression.</summary>
    public static bool TakesName(string function) => function is "contenido" or "salidas" or "utilizacion" or "hito";

    public static bool IsReserved(string text) => Arities.ContainsKey(text) ||
        text.ToLowerInvariant() is "pieza" or "esta" or "tiempo" or "tipo" or "y" or "o" or "no" or "parametro";

    public static bool IsIdentifier(string text) => text.Length > 0 && IsNameStart(text[0]) &&
        text.All(IsNamePart);

    public static Expression Parse(string text) => new Parser(text).Parse();
    public static ExpressionAction ParseAction(string text) => new Parser(text).ParseAction();

    /// <summary>Changes only node identifiers identified by the grammar, preserving spelling and spacing elsewhere.</summary>
    public static string RemapNodes(string text, IReadOnlyDictionary<string, string> mapping, bool action = false)
    {
        var edits = new List<(int Start, int Length, string Replacement)>();
        var parser = new Parser(text, token =>
        {
            if (mapping.TryGetValue(token.Text, out var id) && id != token.Text)
                edits.Add((token.Column - 1, token.Text.Length, id));
        });
        if (action) parser.ParseAction(); else parser.Parse();
        if (edits.Count == 0) return text;
        var result = new System.Text.StringBuilder(text);
        for (var i = edits.Count - 1; i >= 0; i--)
        {
            var edit = edits[i];
            result.Remove(edit.Start, edit.Length).Insert(edit.Start, edit.Replacement);
        }
        return result.ToString();
    }

    private static bool IsNameStart(char character) => char.IsLetter(character) || character == '_';
    private static bool IsNamePart(char character) => char.IsLetterOrDigit(character) || character == '_';

    private sealed class Parser
    {
        private readonly ExpressionTokens _tokens;
        private Token _current;

        private readonly Action<Token>? _nodeReference;

        internal Parser(string text, Action<Token>? nodeReference = null)
        {
            _nodeReference = nodeReference;
            _tokens = new ExpressionTokens(text);
            _current = _tokens.Next();
        }

        internal Expression Parse()
        {
            var expression = ReadExpression();
            End();
            return expression;
        }

        internal ExpressionAction ParseAction()
        {
            var name = Expect(TokenKind.Name, "escribe el nombre del destino.");
            var target = ReadReference(name, true);
            if (_current is not { Kind: TokenKind.Equal, Text: "=" })
                throw Error(_current, "se esperaba '=' después del destino.");
            Advance();
            var value = ReadExpression();
            End();
            return new ExpressionAction(target, value);
        }

        private Expression ReadExpression(int minimum = 1, int depth = 0)
        {
            if (depth == 128) throw Error(_current, "simplifica los paréntesis u operadores anidados.");
            var left = ReadPrefix(depth);
            while (Binary(_current) is (var operation, var priority) && priority >= minimum)
            {
                Advance();
                left = new BinaryExpression(operation, left, ReadExpression(priority + 1, depth + 1));
            }
            return left;
        }

        private Expression ReadPrefix(int depth)
        {
            var token = Advance();
            switch (token.Kind)
            {
                case TokenKind.Minus:
                    return new UnaryExpression(UnaryOperator.Negate, ReadExpression(7, depth + 1));
                case TokenKind.Number:
                    if (double.TryParse(token.Text.Replace(',', '.'), NumberStyles.Float,
                            CultureInfo.InvariantCulture, out var value) && double.IsFinite(value))
                        return new NumberExpression(value);
                    throw Error(token, "escribe un número finito.");
                case TokenKind.Open:
                    var expression = ReadExpression(1, depth + 1);
                    Expect(TokenKind.Close, "se esperaba ')'.");
                    return expression;
                case TokenKind.Name:
                    if (_current.Kind == TokenKind.Dot)
                    {
                        var reference = ReadReference(token);
                        if (!StartsTableLookup(token))
                            return reference;
                        Advance();
                        var row = ReadExpression(1, depth + 1);
                        Expression column = new NumberExpression(1);
                        if (_current.Kind == TokenKind.Separator)
                        {
                            Advance();
                            column = ReadExpression(1, depth + 1);
                        }
                        Expect(TokenKind.Close, "se esperaba ')' al final de la consulta de tabla.");
                        return new TableExpression(reference.Name, row, column);
                    }
                    if (_current.Kind == TokenKind.Open) return ReadCall(token, depth);
                    if (token.Text.Equals("no", StringComparison.OrdinalIgnoreCase))
                        return new UnaryExpression(UnaryOperator.Not, ReadExpression(4, depth + 1));
                    return ReadReference(token);
                default:
                    throw Error(token, "se esperaba un número, un nombre o '('.");
            }
        }

        private bool StartsTableLookup(Token owner) =>
            owner.Text.Equals("tabla", StringComparison.OrdinalIgnoreCase) && _current.Kind == TokenKind.Open;

        private ReferenceExpression ReadReference(Token name, bool target = false)
        {
            if (_current.Kind == TokenKind.Dot)
            {
                Advance();
                var member = Expect(TokenKind.Name, "escribe un nombre después de '.'.");
                if (ExpressionValidation.IsPiece(name.Text) && member.Text == "atributo" && _current.Kind == TokenKind.Dot)
                {
                    Advance();
                    return new ReferenceExpression(name.Text, Expect(TokenKind.Name, "escribe el nombre del atributo.").Text)
                    { ExplicitAttribute = true };
                }
                if (!StartsTableLookup(name) && !ExpressionValidation.IsPiece(name.Text) &&
                    !ExpressionValidation.IsCurrent(name.Text) && !ExpressionValidation.IsParameter(name.Text))
                    _nodeReference?.Invoke(name);
                return new ReferenceExpression(name.Text, member.Text);
            }
            if (name.Text.Equals("tiempo", StringComparison.OrdinalIgnoreCase) && !target)
                return new ReferenceExpression(null, "tiempo");
            if (IsReserved(name.Text))
                throw Error(name, $"'{name.Text}' es una palabra reservada. Usa 'pieza.{name.Text}' para un atributo existente.");
            return new ReferenceExpression(null, name.Text);
        }

        private CallExpression ReadCall(Token token, int depth)
        {
            if (!Arities.TryGetValue(token.Text, out var arity))
            {
                if (!DistributionFamilies.TryFromFunction(token.Text, out var family))
                    throw Error(token, $"la función '{token.Text}' no existe.");
                arity = DistributionFamilies.Info(family).Parameters.Length;
            }
            var name = token.Text.ToLowerInvariant();
            Advance();
            var arguments = ImmutableArray.CreateBuilder<Expression>();
            if (TakesName(name))
            {
                var node = Expect(TokenKind.Name, name == "hito" ? "escribe el nombre del hito." : "escribe el identificador del elemento.");
                if (name != "hito") _nodeReference?.Invoke(node);
                arguments.Add(new ReferenceExpression(null, node.Text));
            }
            else if (_current.Kind != TokenKind.Close)
            {
                do
                {
                    arguments.Add(ReadExpression(1, depth + 1));
                    if (_current.Kind != TokenKind.Separator) break;
                    Advance();
                } while (true);
            }
            // exponencial also takes FlexSim's (location; mean).
            if (name == "exponencial" && arguments.Count is not (1 or 2))
                throw Error(token, "'exponencial' requiere 1 o 2 argumento(s) separados por ';': la media, o la ubicación y la media.");
            if (name != "exponencial" && arguments.Count != arity)
                throw Error(token, $"'{name}' requiere {arity} argumento(s) separados por ';'.");
            Expect(TokenKind.Close, "se esperaba ')' o ';' entre argumentos.");
            return new CallExpression(name, arguments.ToImmutable());
        }

        private void End() => Expect(TokenKind.End, "se esperaba un operador o el final de la expresión.");

        private Token Expect(TokenKind kind, string message) =>
            _current.Kind == kind ? Advance() : throw Error(_current, message);

        private Token Advance()
        {
            var previous = _current;
            if (previous.Kind != TokenKind.End) _current = _tokens.Next();
            return previous;
        }

        private static ExpressionException Error(Token token, string message) => new(token.Column, message);

        private static (BinaryOperator, int)? Binary(Token token) => token.Kind switch
        {
            TokenKind.Plus => (BinaryOperator.Add, 5),
            TokenKind.Minus => (BinaryOperator.Subtract, 5),
            TokenKind.Times => (BinaryOperator.Multiply, 6),
            TokenKind.Divide => (BinaryOperator.Divide, 6),
            TokenKind.Less => (BinaryOperator.Less, 4),
            TokenKind.LessOrEqual => (BinaryOperator.LessOrEqual, 4),
            TokenKind.Greater => (BinaryOperator.Greater, 4),
            TokenKind.GreaterOrEqual => (BinaryOperator.GreaterOrEqual, 4),
            TokenKind.Equal => (BinaryOperator.Equal, 4),
            TokenKind.NotEqual => (BinaryOperator.NotEqual, 4),
            TokenKind.Name when token.Text.Equals("y", StringComparison.OrdinalIgnoreCase) => (BinaryOperator.And, 2),
            TokenKind.Name when token.Text.Equals("o", StringComparison.OrdinalIgnoreCase) => (BinaryOperator.Or, 1),
            _ => null
        };
    }

    private sealed class ExpressionTokens(string text)
    {
        private const int MaxTokens = 1024;
        private int _index, _read;

        internal Token Next()
        {
            while (_index < text.Length && char.IsWhiteSpace(text[_index])) _index++;
            var start = _index;
            if (_index == text.Length) return new Token(TokenKind.End, "", start + 1);
            if (++_read > MaxTokens)
                throw new ExpressionException(start + 1, "simplifica la expresión o divídela en varias acciones.");
            var character = text[_index++];
            var kind = character switch
            {
                '+' => TokenKind.Plus,
                '-' => TokenKind.Minus,
                '*' => TokenKind.Times,
                '/' => TokenKind.Divide,
                '(' => TokenKind.Open,
                ')' => TokenKind.Close,
                ';' => TokenKind.Separator,
                '<' when Take('=') => TokenKind.LessOrEqual,
                '<' when Take('>') => TokenKind.NotEqual,
                '<' => TokenKind.Less,
                '>' when Take('=') => TokenKind.GreaterOrEqual,
                '>' => TokenKind.Greater,
                '≤' => TokenKind.LessOrEqual,
                '≥' => TokenKind.GreaterOrEqual,
                '≠' => TokenKind.NotEqual,
                '!' when Take('=') => TokenKind.NotEqual,
                '=' when Take('=') => TokenKind.Equal,
                '=' => TokenKind.Equal,
                '.' when !NextDigit() => TokenKind.Dot,
                '.' or ',' when NextDigit() => ReadNumber(true),
                _ when char.IsAsciiDigit(character) => ReadNumber(false),
                _ when IsNameStart(character) => ReadName(),
                _ => throw new ExpressionException(start + 1, $"el símbolo '{character}' no es válido.")
            };
            return new Token(kind, text[start.._index], start + 1);
        }

        private bool NextDigit() => _index < text.Length && char.IsAsciiDigit(text[_index]);

        private TokenKind ReadNumber(bool hasDecimal)
        {
            while (NextDigit()) _index++;
            if (!hasDecimal && _index < text.Length && text[_index] is '.' or ',')
            {
                _index++;
                while (NextDigit()) _index++;
            }
            if (_index < text.Length && text[_index] is 'e' or 'E')
            {
                _index++;
                if (_index < text.Length && text[_index] is '+' or '-') _index++;
                while (NextDigit()) _index++;
            }
            return TokenKind.Number;
        }

        private TokenKind ReadName()
        {
            while (_index < text.Length && IsNamePart(text[_index])) _index++;
            return TokenKind.Name;
        }

        private bool Take(char character)
        {
            if (_index == text.Length || text[_index] != character) return false;
            _index++;
            return true;
        }
    }

    private readonly record struct Token(TokenKind Kind, string Text, int Column);
    private enum TokenKind
    {
        End, Name, Number, Dot, Open, Close, Separator, Plus, Minus, Times, Divide,
        Less, LessOrEqual, Greater, GreaterOrEqual, Equal, NotEqual
    }
}
