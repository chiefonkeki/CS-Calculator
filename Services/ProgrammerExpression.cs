using System.Numerics;

namespace CSculator.Services;

public static class ProgrammerExpression
{
    private const string Digits = "0123456789ABCDEF";

    private static readonly Dictionary<string, TokenType> Words = new()
    {
        ["AND"] = TokenType.And, ["OR"] = TokenType.Or, ["XOR"] = TokenType.Xor,
        ["NAND"] = TokenType.Nand, ["NOR"] = TokenType.Nor, ["NOT"] = TokenType.Not,
        ["MOD"] = TokenType.Mod, ["TWOS"] = TokenType.Twos
    };

    public static BigInteger Evaluate(string expression, int numberBase)
    {
        var tokens = Tokenize(expression, numberBase);
        return new Parser(tokens).Parse();
    }

    private static List<Token> Tokenize(string expression, int numberBase)
    {
        var text = expression.Replace('−', '-').Replace('×', '*').Replace('÷', '/');
        var tokens = new List<Token>();
        var i = 0;

        while (i < text.Length)
        {
            var c = text[i];

            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }

            // A run of letters/digits is either a word (AND, mod...) or a number
            if (char.IsLetterOrDigit(c))
            {
                var start = i;
                while (i < text.Length && char.IsLetterOrDigit(text[i])) i++;
                var word = text[start..i].ToUpperInvariant();

                if (Words.TryGetValue(word, out var wordType))
                    tokens.Add(new Token(wordType));
                else
                    tokens.Add(new Token(TokenType.Number, ParseNumber(word, numberBase)));
                continue;
            }

            if (c == '<' || c == '>')
            {
                if (i + 1 < text.Length && text[i + 1] == c)
                {
                    tokens.Add(new Token(c == '<' ? TokenType.ShiftLeft : TokenType.ShiftRight));
                    i += 2;
                    continue;
                }
                throw new FormatException("Invalid expression");
            }

            var type = c switch
            {
                '+' => TokenType.Plus,
                '-' => TokenType.Minus,
                '*' => TokenType.Multiply,
                '/' => TokenType.Divide,
                '(' => TokenType.LeftParenthesis,
                ')' => TokenType.RightParenthesis,
                _ => throw new FormatException("Invalid expression")
            };
            tokens.Add(new Token(type));
            i++;
        }

        tokens.Add(new Token(TokenType.End));
        return tokens;
    }

    private static BigInteger ParseNumber(string digits, int numberBase)
    {
        BigInteger value = BigInteger.Zero;
        foreach (var c in digits)
        {
            var d = Digits.IndexOf(c);
            if (d < 0 || d >= numberBase)
            {
                throw new FormatException(numberBase == 2
                    ? "Binary accepts only 0 and 1."
                    : $"Base {numberBase} accepts only digits {Digits[0]} to {Digits[numberBase - 1]}.");
            }
            value = value * numberBase + d;
        }

        var limit = numberBase == 10
            ? (BigInteger.One << (BitwiseOperations.BitLength - 1)) - 1
            : (BigInteger.One << BitwiseOperations.BitLength) - 1;

        if (value > limit)
            throw new FormatException($"Value does not fit in {BitwiseOperations.BitLength} bits.");

        return BitwiseOperations.Wrap(value);
    }

    private enum TokenType
    {
        Number, Plus, Minus, Multiply, Divide, Mod,
        And, Or, Xor, Nand, Nor, Not, Twos,
        ShiftLeft, ShiftRight, LeftParenthesis, RightParenthesis, End
    }

    private readonly record struct Token(TokenType Type, BigInteger Value = default);

    // Lowest precedence first: OR/NOR < XOR < AND/NAND < shifts < + - < × ÷ mod < unary
    private sealed class Parser(List<Token> tokens)
    {
        private int _position;
        private Token Current => tokens[_position];

        public BigInteger Parse()
        {
            var value = ParseOr();
            if (Current.Type != TokenType.End) throw new FormatException("Invalid expression");
            return value;
        }

        private BigInteger ParseOr()
        {
            var value = ParseXor();
            while (true)
            {
                if (Match(TokenType.Or)) value = BitwiseOperations.Or(value, ParseXor());
                else if (Match(TokenType.Nor)) value = BitwiseOperations.Nor(value, ParseXor());
                else return value;
            }
        }

        private BigInteger ParseXor()
        {
            var value = ParseAnd();
            while (Match(TokenType.Xor)) value = BitwiseOperations.Xor(value, ParseAnd());
            return value;
        }

        private BigInteger ParseAnd()
        {
            var value = ParseShift();
            while (true)
            {
                if (Match(TokenType.And)) value = BitwiseOperations.And(value, ParseShift());
                else if (Match(TokenType.Nand)) value = BitwiseOperations.Nand(value, ParseShift());
                else return value;
            }
        }

        private BigInteger ParseShift()
        {
            var value = ParseAdd();
            while (true)
            {
                if (Match(TokenType.ShiftLeft)) value = BitwiseOperations.ShiftLeft(value, ParseAdd());
                else if (Match(TokenType.ShiftRight)) value = BitwiseOperations.ShiftRight(value, ParseAdd());
                else return value;
            }
        }

        private BigInteger ParseAdd()
        {
            var value = ParseMultiply();
            while (true)
            {
                if (Match(TokenType.Plus)) value = BitwiseOperations.Wrap(value + ParseMultiply());
                else if (Match(TokenType.Minus)) value = BitwiseOperations.Wrap(value - ParseMultiply());
                else return value;
            }
        }

        private BigInteger ParseMultiply()
        {
            var value = ParseUnary();
            while (true)
            {
                if (Match(TokenType.Multiply))
                {
                    value = BitwiseOperations.Wrap(value * ParseUnary());
                }
                else if (Match(TokenType.Divide))
                {
                    var divisor = ParseUnary();
                    if (divisor.IsZero) throw new DivideByZeroException();
                    value = BitwiseOperations.Wrap(BigInteger.Divide(value, divisor));
                }
                else if (Match(TokenType.Mod))
                {
                    var divisor = ParseUnary();
                    if (divisor.IsZero) throw new DivideByZeroException();
                    value = BigInteger.Remainder(value, divisor);
                }
                else
                {
                    return value;
                }
            }
        }

        private BigInteger ParseUnary()
        {
            if (Match(TokenType.Plus)) return ParseUnary();
            if (Match(TokenType.Minus)) return BitwiseOperations.Wrap(-ParseUnary());
            if (Match(TokenType.Not)) return BitwiseOperations.Not(ParseUnary());

            if (Match(TokenType.Twos))
            {
                if (!Match(TokenType.LeftParenthesis)) throw new FormatException("Invalid expression");
                var inner = ParseOr();
                if (!Match(TokenType.RightParenthesis)) throw new FormatException("Invalid expression");
                return BitwiseOperations.TwosComplement(inner);
            }

            return ParsePrimary();
        }

        private BigInteger ParsePrimary()
        {
            if (Match(TokenType.LeftParenthesis))
            {
                var value = ParseOr();
                if (!Match(TokenType.RightParenthesis)) throw new FormatException("Invalid expression");
                return value;
            }

            if (Current.Type != TokenType.Number) throw new FormatException("Invalid expression");
            return tokens[_position++].Value;
        }

        private bool Match(TokenType type)
        {
            if (Current.Type != type) return false;
            _position++;
            return true;
        }
    }
}