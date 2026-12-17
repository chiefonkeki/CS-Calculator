using CSculator.Services.Library;

namespace CSculator.Services.Parsing;

/// <summary>
/// Evaluates tokens using the grammar below. Precedence is handled by
/// the nesting of the methods, from lowest to highest:
///
///   sum     := product (('+' | '-') product)*
///   product := unary (('*' | '/') unary)*
///   unary   := ('+' | '-') unary | power
///   power   := value ('^' unary)?        (right-associative)
///   value   := number | name | '(' sum ')' | name '(' sum ')'
/// </summary>
public sealed class Parser
{
    private readonly IReadOnlyList<Token> _tokens;
    private readonly IMathLibrary _library;
    private int _position;

    public Parser(IReadOnlyList<Token> tokens, IMathLibrary library)
    {
        _tokens = tokens;
        _library = library;
    }

    private Token Current => _tokens[_position];

    public double Parse()
    {
        var value = ParseSum();
        Expect(TokenKind.End);
        return value;
    }

    private double ParseSum()
    {
        var value = ParseProduct();

        while (true)
        {
            if (TryConsumeOperator("+"))
            {
                value += ParseProduct();
            }
            else if (TryConsumeOperator("-"))
            {
                value -= ParseProduct();
            }
            else
            {
                return value;
            }
        }
    }

    private double ParseProduct()
    {
        var value = ParseUnary();

        while (true)
        {
            if (TryConsumeOperator("*"))
            {
                value *= ParseUnary();
            }
            else if (TryConsumeOperator("/"))
            {
                var divisor = ParseUnary();
                if (divisor == 0)
                {
                    throw new DivideByZeroException();
                }

                value /= divisor;
            }
            else
            {
                return value;
            }
        }
    }

    private double ParseUnary()
    {
        if (TryConsumeOperator("+"))
        {
            return ParseUnary();
        }

        if (TryConsumeOperator("-"))
        {
            return -ParseUnary();
        }

        return ParsePower();
    }

    private double ParsePower()
    {
        var baseValue = ParseValue();

        return TryConsumeOperator("^")
            ? Math.Pow(baseValue, ParseUnary())
            : baseValue;
    }

    private double ParseValue()
    {
        var token = Current;

        switch (token.Kind)
        {
            case TokenKind.Number:
                _position++;
                return token.Value;

            case TokenKind.LeftParen:
                return ParseParenthesized();

            case TokenKind.Name:
                _position++;
                return ParseName(token.Text);

            default:
                throw new FormatException("Expected a number, name, or '('.");
        }
    }

    // A name is either a constant (e, π) or a function call (abs(...), √(...)).
    private double ParseName(string name)
    {
        if (_library.TryGetConstant(name, out var constant))
        {
            return constant;
        }

        if (_library.TryGetFunction(name, out var function))
        {
            return function(ParseParenthesized());
        }

        throw new FormatException($"Unknown name '{name}'.");
    }

    private double ParseParenthesized()
    {
        Expect(TokenKind.LeftParen);
        var value = ParseSum();
        Expect(TokenKind.RightParen);
        return value;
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