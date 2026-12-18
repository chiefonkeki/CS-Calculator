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
    private int _position;

    public ProgrammerParser(IReadOnlyList<ProgrammerToken> tokens)
    {
        _tokens = tokens;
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
                value |= ParseXor();
            }
            else if (TryConsume("NOR"))
            {
                value = ~(value | ParseXor());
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
            value ^= ParseAnd();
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
                value &= ParseShift();
            }
            else if (TryConsume("NAND"))
            {
                value = ~(value & ParseShift());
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
                value <<= ShiftCount(ParseSum());
            }
            else if (TryConsume(">>"))
            {
                value >>= ShiftCount(ParseSum());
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
                value = checked(value + ParseProduct());
            }
            else if (TryConsume("-"))
            {
                value = checked(value - ParseProduct());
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
                value = checked(value * ParseUnary());
            }
            else if (TryConsume("/"))
            {
                value = Divide(value, ParseUnary());
            }
            else if (TryConsume("%") || TryConsume("MOD"))
            {
                value = Remainder(value, ParseUnary());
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
            return ~ParseUnary();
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
            return checked(-inner);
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