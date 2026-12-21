using System.Numerics;

namespace CSculator.Services.Programmer;

/// <summary>
/// Evaluates programmer tokens with C-style precedence, lowest to highest,
/// wrapping results into the configured bit width and signedness.
/// </summary>
public sealed class ProgrammerParser
{
    private readonly IReadOnlyList<ProgrammerToken> _tokens;
    private readonly List<string>? _steps;
    private readonly int _bits;
    private readonly bool _signed;
    private readonly BigInteger _modulus;
    private readonly BigInteger _mask;
    private readonly BigInteger _minValue;
    private readonly BigInteger _maxValue;
    private int _position;

    public ProgrammerParser(
        IReadOnlyList<ProgrammerToken> tokens,
        List<string>? steps = null,
        int bits = 64,
        bool signed = true)
    {
        _tokens = tokens;
        _steps = steps;
        _bits = bits;
        _signed = signed;
        _modulus = BigInteger.One << bits;
        _mask = _modulus - 1;
        var half = _modulus >> 1;
        _minValue = signed ? -half : 0;
        _maxValue = signed ? half - 1 : _mask;
    }

    private ProgrammerToken Current => _tokens[_position];

    public BigInteger Parse()
    {
        var value = ParseOr();
        Expect(ProgrammerTokenKind.End);
        return value;
    }

    private BigInteger ParseOr()
    {
        var value = ParseXor();

        while (true)
        {
            if (TryConsume("|") || TryConsume("OR"))
            {
                var right = ParseXor();
                var result = Wrap(value | right);
                Log(value, "OR", right, result);
                value = result;
            }
            else if (TryConsume("NOR"))
            {
                var right = ParseXor();
                var result = Wrap(~(value | right));
                Log(value, "NOR", right, result);
                value = result;
            }
            else
            {
                return value;
            }
        }
    }

    private BigInteger ParseXor()
    {
        var value = ParseAnd();

        while (TryConsume("^") || TryConsume("XOR"))
        {
            var right = ParseAnd();
            var result = Wrap(value ^ right);
            Log(value, "XOR", right, result);
            value = result;
        }

        return value;
    }

    private BigInteger ParseAnd()
    {
        var value = ParseShift();

        while (true)
        {
            if (TryConsume("&") || TryConsume("AND"))
            {
                var right = ParseShift();
                var result = Wrap(value & right);
                Log(value, "AND", right, result);
                value = result;
            }
            else if (TryConsume("NAND"))
            {
                var right = ParseShift();
                var result = Wrap(~(value & right));
                Log(value, "NAND", right, result);
                value = result;
            }
            else
            {
                return value;
            }
        }
    }

    private BigInteger ParseShift()
    {
        var value = ParseSum();

        while (true)
        {
            if (TryConsume("<<"))
            {
                var count = ShiftCount(ParseSum());
                var raw = value << count;
                var result = WrapAndLogOverflow(raw);
                Log(value, "<<", count, result);
                value = result;
            }
            else if (TryConsume(">>"))
            {
                var count = ShiftCount(ParseSum());
                var result = Wrap(value >> count);
                Log(value, ">>", count, result);
                value = result;
            }
            else
            {
                return value;
            }
        }
    }

    private BigInteger ParseSum()
    {
        var value = ParseProduct();

        while (true)
        {
            if (TryConsume("+"))
            {
                var right = ParseProduct();
                var result = WrapAndLogOverflow(value + right);
                Log(value, "+", right, result);
                value = result;
            }
            else if (TryConsume("-"))
            {
                var right = ParseProduct();
                var result = WrapAndLogOverflow(value - right);
                Log(value, "-", right, result);
                value = result;
            }
            else
            {
                return value;
            }
        }
    }

    private BigInteger ParseProduct()
    {
        var value = ParseUnary();

        while (true)
        {
            if (TryConsume("*"))
            {
                var right = ParseUnary();
                var result = WrapAndLogOverflow(value * right);
                Log(value, "*", right, result);
                value = result;
            }
            else if (TryConsume("/"))
            {
                var right = ParseUnary();
                if (right == 0)
                {
                    throw new DivideByZeroException();
                }

                var result = WrapAndLogOverflow(value / right);
                Log(value, "/", right, result);
                value = result;
            }
            else if (TryConsume("%") || TryConsume("MOD"))
            {
                var right = ParseUnary();
                if (right == 0)
                {
                    throw new DivideByZeroException();
                }

                var result = Wrap(value % right);
                Log(value, "MOD", right, result);
                value = result;
            }
            else
            {
                return value;
            }
        }
    }

    private BigInteger ParseUnary()
    {
        if (TryConsume("-"))
        {
            var operand = ParseUnary();
            var result = WrapAndLogOverflow(-operand);
            _steps?.Add($"-{operand} = {result}");
            return result;
        }

        if (TryConsume("~") || TryConsume("NOT"))
        {
            var operand = ParseUnary();
            var result = Wrap(~operand);
            _steps?.Add($"NOT {operand} = {result}");
            return result;
        }

        if (TryConsume("+"))
        {
            return ParseUnary();
        }

        if (TryConsume("TWOS"))
        {
            Expect(ProgrammerTokenKind.LeftParen);
            var inner = ParseOr();
            Expect(ProgrammerTokenKind.RightParen);
            var result = WrapAndLogOverflow(-inner);
            _steps?.Add($"TWOS({inner}) = {result}");
            return result;
        }

        return ParseValue();
    }

    private BigInteger ParseValue()
    {
        if (Current.Kind == ProgrammerTokenKind.Number)
        {
            var token = _tokens[_position++];
            var wrapped = Wrap(token.Value);
            if (!string.Equals(token.Text, wrapped.ToString(), StringComparison.Ordinal))
            {
                _steps?.Add($"{token.Text} = {wrapped} (decimal)");
            }
            return wrapped;
        }

        if (Current.Kind == ProgrammerTokenKind.LeftParen)
        {
            _position++;
            var value = ParseOr();
            Expect(ProgrammerTokenKind.RightParen);
            return value;
        }

        throw new FormatException("Expected a number or '('.");
    }

    private BigInteger Wrap(BigInteger raw)
    {
        var pattern = raw & _mask;
        return _signed && pattern > _maxValue ? pattern - _modulus : pattern;
    }

    private BigInteger WrapAndLogOverflow(BigInteger raw)
    {
        var wrapped = Wrap(raw);
        if (raw < _minValue || raw > _maxValue)
        {
            _steps?.Add($"Overflow: {raw} wrapped to {_bits}-bit {(_signed ? "signed" : "unsigned")} = {wrapped}");
        }
        return wrapped;
    }

    private void Log(BigInteger left, string op, BigInteger right, BigInteger result) =>
        _steps?.Add($"{left} {op} {right} = {result}");

    private int ShiftCount(BigInteger count)
    {
        if (count < 0)
        {
            throw new FormatException("Shift amount cannot be negative.");
        }

        if (count >= _bits)
        {
            throw new FormatException($"Shift amount must be between 0 and {_bits - 1}.");
        }

        return (int)count;
    }

    private void Expect(ProgrammerTokenKind kind)
    {
        if (Current.Kind != kind)
        {
            throw new FormatException($"Expected {kind} but found {Current.Kind}.");
        }

        _position++;
    }

    private bool TryConsume(string op)
    {
        if (Current.Kind != ProgrammerTokenKind.Operator || Current.Text != op)
        {
            return false;
        }

        _position++;
        return true;
    }
}
