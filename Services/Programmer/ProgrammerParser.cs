namespace CSculator.Services.Programmer;

/// <summary>
/// Evaluates programmer tokens with C-style precedence, lowest to highest.
/// Symbols and words are interchangeable: "&amp;" and "AND", "|" and "OR", "^" and "XOR", "%" and "MOD".
///
///   or      := xor (('|' | 'OR' | 'NOR') xor)*
///   xor     := and (('^' | 'XOR') and)*
///   and     := shift (('&amp;' | 'AND' | 'NAND') shift)*
///   shift   := sum (('&lt;&lt;' | '&gt;&gt;') sum)*
///   sum     := product (('+' | '-') product)*
///   product := unary (('*' | '/' | '%' | 'MOD') unary)*
///   unary   := ('-' | '+' | '~' | 'NOT') unary
///            | 'TWOS' '(' or ')'
///            | value
///   value   := number | '(' or ')'
/// </summary>
public sealed class ProgrammerParser
{
    private readonly IReadOnlyList<ProgrammerToken> _tokens;
    private readonly List<string>? _steps;
    private int _position;

    public ProgrammerParser(IReadOnlyList<ProgrammerToken> tokens, List<string>? steps = null)
    {
        _tokens = tokens;
        _steps = steps;
    }

    private ProgrammerToken Current => _tokens[_position];

    public long Parse()
    {
        var value = ParseOr();
        Expect(ProgrammerTokenKind.End);
        return value;
    }

    private long ParseOr()
    {
        var value = ParseXor();

        while (true)
        {
            if (TryConsume("|") || TryConsume("OR"))
            {
                var right = ParseXor();
                var result = value | right;
                Log(value, "OR", right, result);
                value = result;
            }
            else if (TryConsume("NOR"))
            {
                var right = ParseXor();
                var result = ~(value | right);
                Log(value, "NOR", right, result);
                value = result;
            }
            else
            {
                return value;
            }
        }
    }

    private long ParseXor()
    {
        var value = ParseAnd();

        while (TryConsume("^") || TryConsume("XOR"))
        {
            var right = ParseAnd();
            var result = value ^ right;
            Log(value, "XOR", right, result);
            value = result;
        }

        return value;
    }

    private long ParseAnd()
    {
        var value = ParseShift();

        while (true)
        {
            if (TryConsume("&") || TryConsume("AND"))
            {
                var right = ParseShift();
                var result = value & right;
                Log(value, "AND", right, result);
                value = result;
            }
            else if (TryConsume("NAND"))
            {
                var right = ParseShift();
                var result = ~(value & right);
                Log(value, "NAND", right, result);
                value = result;
            }
            else
            {
                return value;
            }
        }
    }

    private long ParseShift()
    {
        var value = ParseSum();

        while (true)
        {
            if (TryConsume("<<"))
            {
                var count = ShiftCount(ParseSum());
                var result = value << count;
                Log(value, "<<", count, result);
                value = result;
            }
            else if (TryConsume(">>"))
            {
                var count = ShiftCount(ParseSum());
                var result = value >> count;
                Log(value, ">>", count, result);
                value = result;
            }
            else
            {
                return value;
            }
        }
    }

    private long ParseSum()
    {
        var value = ParseProduct();

        while (true)
        {
            if (TryConsume("+"))
            {
                var right = ParseProduct();
                var result = checked(value + right);
                Log(value, "+", right, result);
                value = result;
            }
            else if (TryConsume("-"))
            {
                var right = ParseProduct();
                var result = checked(value - right);
                Log(value, "-", right, result);
                value = result;
            }
            else
            {
                return value;
            }
        }
    }

    private long ParseProduct()
    {
        var value = ParseUnary();

        while (true)
        {
            if (TryConsume("*"))
            {
                var right = ParseUnary();
                var result = checked(value * right);
                Log(value, "*", right, result);
                value = result;
            }
            else if (TryConsume("/"))
            {
                var right = ParseUnary();
                var result = Divide(value, right);
                Log(value, "/", right, result);
                value = result;
            }
            else if (TryConsume("%") || TryConsume("MOD"))
            {
                var right = ParseUnary();
                var result = Remainder(value, right);
                Log(value, "MOD", right, result);
                value = result;
            }
            else
            {
                return value;
            }
        }
    }

    private long ParseUnary()
    {
        if (TryConsume("-"))
        {
            return checked(-ParseUnary());
        }

        if (TryConsume("~") || TryConsume("NOT"))
        {
            var operand = ParseUnary();
            var result = ~operand;
            _steps?.Add($"NOT {operand} = {result}");
            return result;
        }

        if (TryConsume("+"))
        {
            return ParseUnary();
        }

        if (TryConsume("TWOS"))
        {
            // Two's complement of a 64-bit value is its negation.
            Expect(ProgrammerTokenKind.LeftParen);
            var inner = ParseOr();
            Expect(ProgrammerTokenKind.RightParen);
            var result = checked(-inner);
            _steps?.Add($"TWOS({inner}) = {result}");
            return result;
        }

        return ParseValue();
    }

    private long ParseValue()
    {
        if (Current.Kind == ProgrammerTokenKind.Number)
        {
            return _tokens[_position++].Value;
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

    private void Log(long left, string op, long right, long result) =>
        _steps?.Add($"{left} {op} {right} = {result}");

    // Integer division truncates toward zero, as in C#.
    private static long Divide(long a, long b)
    {
        if (b == 0)
        {
            throw new DivideByZeroException();
        }

        return a / b;
    }

    // The remainder takes the sign of the dividend, as in C#.
    private static long Remainder(long a, long b)
    {
        if (b == 0)
        {
            throw new DivideByZeroException();
        }

        return a % b;
    }

    private static int ShiftCount(long count)
    {
        if (count < 0 || count > 63)
        {
            throw new FormatException("Shift count must be between 0 and 63.");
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