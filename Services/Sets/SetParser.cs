using System.Globalization;
using CSculator.Services.Parsing;

namespace CSculator.Services.Sets;

/// <summary>
/// Evaluates set tokens. Supports assignment (A = {1, 2}), variables (A, B, C, U),
/// nested sets, ∅/Ø, complement ('), cardinality n( ), power set P( ),
/// and operators ∪, ∩, \ / ∖, Δ / ∆, ⊂, ⊆.
/// </summary>
public sealed class SetParser
{
    private readonly IReadOnlyList<Token> _tokens;
    private readonly SetMemory _memory;
    private readonly Func<SetValue>? _universeProvider;
    private readonly List<string>? _steps;
    private int _position;

    public SetParser(
        IReadOnlyList<Token> tokens,
        SetMemory memory,
        List<string>? steps = null,
        Func<SetValue>? universeProvider = null)
    {
        _tokens = tokens;
        _memory = memory;
        _steps = steps;
        _universeProvider = universeProvider;
    }

    private Token Current => _tokens[_position];
    private Token Peek(int offset = 1) =>
        _position + offset < _tokens.Count ? _tokens[_position + offset] : _tokens[^1];

    public string Parse()
    {
        // Assignment: NAME = set.
        if (Current.Kind == TokenKind.Name &&
            Current.Text != "∅" &&
            Peek().Kind == TokenKind.Operator &&
            Peek().Text == "=")
        {
            var name = Current.Text;
            _position += 2;

            var value = ParseUnion();
            Expect(TokenKind.End);

            _memory.Store(name, value);
            var text = SetOperations.Format(value);
            _steps?.Add($"{name} = {text}");
            return text;
        }

        // Top-level cardinality: n(expr)
        if (Current.Kind == TokenKind.Name &&
            Current.Text == "n" &&
            Peek().Kind == TokenKind.LeftParen &&
            IsOnlyCardinalityExpression())
        {
            _position += 2;
            var inner = ParseUnion();
            Expect(TokenKind.RightParen);
            Expect(TokenKind.End);
            return inner.Elements.Count.ToString(CultureInfo.InvariantCulture);
        }

        var left = ParseUnion();

        if (TryConsumeOperator("⊂") || TryConsumeOperator("⊆"))
        {
            var right = ParseUnion();
            Expect(TokenKind.End);

            var isSubset = SetOperations.IsSubset(left, right);
            var text = isSubset ? "True" : "False";
            _steps?.Add($"{SetOperations.Format(left)} ⊂ {SetOperations.Format(right)} = {text}");
            return text;
        }

        Expect(TokenKind.End);
        return SetOperations.Format(left);
    }

    private bool IsOnlyCardinalityExpression()
    {
        var depth = 0;
        for (var i = _position + 1; i < _tokens.Count - 1; i++)
        {
            if (_tokens[i].Kind == TokenKind.LeftParen) depth++;
            else if (_tokens[i].Kind == TokenKind.RightParen)
            {
                depth--;
                if (depth == 0)
                {
                    return i == _tokens.Count - 2;
                }
            }
        }
        return false;
    }

    private SetValue ParseUnion()
    {
        var value = ParseIntersection();

        while (true)
        {
            if (TryConsumeOperator("∪"))
            {
                value = Binary("∪", value, ParseIntersection(), SetOperations.Union);
            }
            else if (TryConsumeOperator("\\"))
            {
                value = Binary("\\", value, ParseIntersection(), SetOperations.Difference);
            }
            else if (TryConsumeOperator("Δ"))
            {
                value = Binary("Δ", value, ParseIntersection(), SetOperations.SymmetricDifference);
            }
            else
            {
                return value;
            }
        }
    }

    private SetValue ParseIntersection()
    {
        var value = ParsePostfix();

        while (TryConsumeOperator("∩"))
        {
            value = Binary("∩", value, ParsePostfix(), SetOperations.Intersection);
        }

        return value;
    }

    private SetValue ParsePostfix()
    {
        var value = ParseAtom();

        while (TryConsumeOperator("′"))
        {
            var universe = ResolveUniverse();
            var result = SetOperations.Difference(universe, value);
            _steps?.Add($"{SetOperations.Format(value)}' = {SetOperations.Format(result)}");
            value = result;
        }

        return value;
    }

    private SetValue ParseAtom()
    {
        if (Current.Kind == TokenKind.LeftBrace)
        {
            return ParseLiteral();
        }

        if (Current.Kind == TokenKind.LeftParen)
        {
            _position++;
            var value = ParseUnion();
            Expect(TokenKind.RightParen);
            return value;
        }

        if (Current.Kind == TokenKind.Name && Current.Text == "P" && Peek().Kind == TokenKind.LeftParen)
        {
            _position += 2;
            var inner = ParseUnion();
            Expect(TokenKind.RightParen);
            var power = SetOperations.PowerSet(inner);
            _steps?.Add($"P({SetOperations.Format(inner)}) = {SetOperations.Format(power)}");
            return power;
        }

        if (Current.Kind == TokenKind.Name && Current.Text == "n" && Peek().Kind == TokenKind.LeftParen)
        {
            throw new FormatException("Cardinality n(...) returns a number and cannot be combined with set operators.");
        }

        if (Current.Kind == TokenKind.Name)
        {
            var name = Current.Text;
            _position++;

            if (name == "∅")
            {
                return SetValue.Empty;
            }

            if (name == "U")
            {
                return ResolveUniverse();
            }

            if (!_memory.TryGet(name, out var stored))
            {
                throw new FormatException($"Undefined set '{name}'.");
            }

            return stored;
        }

        throw new FormatException("Expected a set such as {1, 2}, ∅, a set name, or a '('.");
    }

    private SetValue ResolveUniverse()
    {
        if (_memory.TryGet("U", out var explicitU))
        {
            return explicitU;
        }

        if (_universeProvider is not null)
        {
            var inferred = _universeProvider();
            if (inferred.Elements.Count > 0)
            {
                return inferred;
            }
        }

        throw new FormatException("Universal set U is undefined and cannot be inferred.");
    }

    // literal := '{' (element (',' element)*)? '}'
    private SetValue ParseLiteral()
    {
        Expect(TokenKind.LeftBrace);
        var items = new List<SetElement>();

        if (Current.Kind != TokenKind.RightBrace)
        {
            items.Add(ParseElement());

            while (Current.Kind == TokenKind.Comma)
            {
                _position++;
                items.Add(ParseElement());
            }
        }

        Expect(TokenKind.RightBrace);
        return new SetValue(items);
    }

    private SetElement ParseElement()
    {
        if (Current.Kind == TokenKind.LeftBrace)
        {
            return new SetElementSet(ParseLiteral());
        }

        if (Current.Kind == TokenKind.Name && Current.Text == "∅")
        {
            _position++;
            return new SetElementSet(SetValue.Empty);
        }

        var sign = TryConsumeOperator("-") ? -1 : 1;

        if (Current.Kind != TokenKind.Number)
        {
            throw new FormatException("Set elements must be numbers or sets.");
        }

        return new NumberElement(sign * _tokens[_position++].Value);
    }

    private SetValue Binary(
        string symbol,
        SetValue a,
        SetValue b,
        Func<SetValue, SetValue, SetValue> operation)
    {
        var result = operation(a, b);
        _steps?.Add($"{SetOperations.Format(a)} {symbol} {SetOperations.Format(b)} = {SetOperations.Format(result)}");
        return result;
    }

    private void Expect(TokenKind kind)
    {
        if (Current.Kind != kind)
        {
            throw new FormatException($"Expected {kind} but found {Current.Kind}.");
        }

        _position++;
    }

    private bool TryConsumeOperator(string op)
    {
        if (Current.Kind != TokenKind.Operator || Current.Text != op)
        {
            return false;
        }

        _position++;
        return true;
    }
}
