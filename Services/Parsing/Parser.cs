using System.Globalization;
using CSculator.Services.Library;

namespace CSculator.Services.Parsing;

/// <summary>
/// Evaluates tokens using the grammar below. Precedence is handled by the nesting of the
/// methods. When a steps list is supplied, every operation is recorded as it runs.
///
///   sum     := product (('+' | '-') product)*
///   product := unary (('*' | '/' | 'mod') unary)*
///   unary   := ('+' | '-') unary | power
///   power   := value ('^' unary)?        (right-associative)
///   value   := number | name | '(' sum ')' | name '(' sum ')'
///            | name '(' sum ',' sum ')'
/// </summary>
public sealed class Parser
{
    private readonly IReadOnlyList<Token> _tokens;
    private readonly IMathLibrary _library;
    private readonly AngleMode _angle;
    private readonly List<string>? _steps;
    private int _position;

    public Parser(
        IReadOnlyList<Token> tokens,
        IMathLibrary library,
        AngleMode angle = AngleMode.Degrees,
        List<string>? steps = null)
    {
        _tokens = tokens;
        _library = library;
        _angle = angle;
        _steps = steps;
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
                var right = ParseProduct();
                var result = value + right;
                Record($"{Show(value)} + {Show(right)} = {Show(result)}");
                value = result;
            }
            else if (TryConsumeOperator("-"))
            {
                var right = ParseProduct();
                var result = value - right;
                Record($"{Show(value)} - {Show(right)} = {Show(result)}");
                value = result;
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
                var right = ParseUnary();
                var result = value * right;
                Record($"{Show(value)} * {Show(right)} = {Show(result)}");
                value = result;
            }
            else if (TryConsumeOperator("/"))
            {
                var divisor = ParseUnary();
                if (divisor == 0)
                {
                    throw new DivideByZeroException();
                }

                var result = value / divisor;
                Record($"{Show(value)} / {Show(divisor)} = {Show(result)}");
                value = result;
            }
            else if (TryConsumeName("mod"))
            {
                var divisor = ParseUnary();
                var result = BinaryOperations.Mod(value, divisor);
                Record($"{Show(value)} mod {Show(divisor)} = {Show(result)}");
                value = result;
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
            var operand = ParseUnary();
            Record($"negate {Show(operand)} = {Show(-operand)}");
            return -operand;
        }

        return ParsePower();
    }

    private double ParsePower()
    {
        var baseValue = ParseValue();

        if (!TryConsumeOperator("^"))
        {
            return baseValue;
        }

        var exponent = ParseUnary();
        var result = Math.Pow(baseValue, exponent);
        Record($"{Show(baseValue)} ^ {Show(exponent)} = {Show(result)}");
        return result;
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

    // A name is a constant (e, π), a one-argument function (abs, √, log, ln),
    // an angle function (sin, cos, ...), or a two-argument function (mod, GCD, ...).
    private double ParseName(string name)
    {
        if (_library.TryGetConstant(name, out var constant))
        {
            return constant;
        }

        if (_library.TryGetFunction(name, out var function))
        {
            var argument = ParseParenthesized();
            var result = function(argument);
            Record($"{name}({Show(argument)}) = {Show(result)}");
            return result;
        }

        if (_library.TryGetAngleFunction(name, _angle, out var angleFunction))
        {
            var argument = ParseParenthesized();
            var result = angleFunction(argument);
            var unit = _angle == AngleMode.Degrees ? "°" : " rad";
            Record($"{name}({Show(argument)}{unit}) = {Show(result)}");
            return result;
        }

        if (_library.TryGetBinaryFunction(name, out var binary))
        {
            return ParseBinaryArguments(name, binary);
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

    // Reads "(first, second)" for functions such as mod(17, 5).
    private double ParseBinaryArguments(string name, Func<double, double, double> function)
    {
        Expect(TokenKind.LeftParen);
        var first = ParseSum();
        Expect(TokenKind.Comma);
        var second = ParseSum();
        Expect(TokenKind.RightParen);

        var result = function(first, second);
        Record($"{name}({Show(first)}, {Show(second)}) = {Show(result)}");
        return result;
    }

    private void Record(string step) => _steps?.Add(step);

    // Shows a number without trailing zeros, using the invariant culture.
    private static string Show(double value) =>
        value.ToString("G15", CultureInfo.InvariantCulture);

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

    private bool TryConsumeName(string name)
    {
        if (Current.Kind != TokenKind.Name || Current.Text != name)
        {
            return false;
        }

        _position++;
        return true;
    }
}