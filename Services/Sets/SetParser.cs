using CSculator.Services.Parsing;

namespace CSculator.Services.Sets;

/// <summary>
/// Evaluates set tokens. Precedence, from lowest to highest:
///
///   expression := union ('⊂' union)?      (subset check, returns True or False)
///   union      := intersection (('∪' | '\') intersection)*
///   intersection := atom ('∩' atom)*
///   atom       := '{' elements? '}' | '(' union ')'
///   element    := '-'? number
/// </summary>
public sealed class SetParser
{
    private readonly IReadOnlyList<Token> _tokens;
    private int _position;

    public SetParser(IReadOnlyList<Token> tokens)
    {
        _tokens = tokens;
    }

    private Token Current => _tokens[_position];

    public string Parse()
    {
        var left = ParseUnion();

        if (TryConsumeOperator("⊂"))
        {
            var right = ParseUnion();
            Expect(TokenKind.End);
            return SetOperations.IsSubset(left, right) ? "True" : "False";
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
                value = SetOperations.Union(value, ParseIntersection());
            }
            else if (TryConsumeOperator("\\"))
            {
                value = SetOperations.Difference(value, ParseIntersection());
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
            value = SetOperations.Intersection(value, ParseAtom());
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

        throw new FormatException("Expected a set such as {1, 2} or a '('.");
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