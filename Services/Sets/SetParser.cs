using CSculator.Services.Parsing;

namespace CSculator.Services.Sets;

/// <summary>
/// Evaluates set tokens. Supports assignment (A = {1, 2}), named sets, and the operators
/// ∪, ∩, \, and ⊂. When a steps list is supplied, each operation is recorded.
///
///   statement    := name '=' union | union ('⊂' union)?
///   union        := intersection (('∪' | '\') intersection)*
///   intersection := atom ('∩' atom)*
///   atom         := '{' elements? '}' | '(' union ')' | name
/// </summary>
public sealed class SetParser
{
    private readonly IReadOnlyList<Token> _tokens;
    private readonly SetMemory _memory;
    private readonly List<string>? _steps;
    private int _position;

    public SetParser(IReadOnlyList<Token> tokens, SetMemory memory, List<string>? steps = null)
    {
        _tokens = tokens;
        _memory = memory;
        _steps = steps;
    }

    private Token Current => _tokens[_position];

    public string Parse()
    {
        // Assignment: NAME = set. The set is stored, and the result shows the stored value.
        if (Current.Kind == TokenKind.Name && _tokens[_position + 1] is { Kind: TokenKind.Operator, Text: "=" })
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

        var left = ParseUnion();

        if (TryConsumeOperator("⊂"))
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

    private SortedSet<double> ParseUnion()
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
            else
            {
                return value;
            }
        }
    }

    private SortedSet<double> ParseIntersection()
    {
        var value = ParseAtom();

        while (TryConsumeOperator("∩"))
        {
            value = Binary("∩", value, ParseAtom(), SetOperations.Intersection);
        }

        return value;
    }

    private SortedSet<double> ParseAtom()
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

        if (Current.Kind == TokenKind.Name)
        {
            var name = Current.Text;
            _position++;

            if (!_memory.TryGet(name, out var stored))
            {
                throw new FormatException($"Undefined set '{name}'.");
            }

            return new SortedSet<double>(stored);
        }

        throw new FormatException("Expected a set such as {1, 2}, a set name, or a '('.");
    }

    // literal := '{' (element (',' element)*)? '}'
    private SortedSet<double> ParseLiteral()
    {
        Expect(TokenKind.LeftBrace);
        var items = new SortedSet<double>();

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
        return items;
    }

    private double ParseElement()
    {
        var sign = TryConsumeOperator("-") ? -1 : 1;

        if (Current.Kind != TokenKind.Number)
        {
            throw new FormatException("Set elements must be numbers.");
        }

        return sign * _tokens[_position++].Value;
    }

    private SortedSet<double> Binary(
        string symbol,
        SortedSet<double> a,
        SortedSet<double> b,
        Func<SortedSet<double>, SortedSet<double>, SortedSet<double>> operation)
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