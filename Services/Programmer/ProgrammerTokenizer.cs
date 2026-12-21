using System.Numerics;

namespace CSculator.Services.Programmer;

/// <summary>
/// Splits programmer input into tokens. A literal without a prefix uses the mode's base.
/// A prefix overrides it: 0x for hex, 0b for binary, 0o for octal, allowing cross-base expressions.
/// Word operators (AND, OR, XOR, NAND, NOR, NOT, MOD, TWOS) and Unicode bitwise symbols are supported.
/// </summary>
public sealed class ProgrammerTokenizer
{
    private static readonly string[] Words =
        ["AND", "NAND", "OR", "NOR", "XOR", "NOT", "MOD", "TWOS"];

    private const string SingleCharOperators = "+-*/%&|^~";

    private static readonly Dictionary<char, int> PrefixRadix = new()
    {
        ['x'] = 16,
        ['b'] = 2,
        ['o'] = 8,
    };

    public IReadOnlyList<ProgrammerToken> Tokenize(string input, int defaultRadix, int bits = 64)
    {
        // Accept the keypad's Unicode symbols as their ASCII/word equivalents.
        input = input
            .Replace('×', '*')
            .Replace('÷', '/')
            .Replace('−', '-');

        var maxLiteral = (BigInteger.One << bits) - 1;
        var tokens = new List<ProgrammerToken>();
        var position = 0;

        while (position < input.Length)
        {
            var c = input[position];

            if (char.IsWhiteSpace(c))
            {
                position++;
                continue;
            }

            // Check for a word first, so "1AND1" splits into 1, AND, 1.
            var word = MatchWord(input, position);
            if (word is not null)
            {
                tokens.Add(new ProgrammerToken(ProgrammerTokenKind.Operator, word));
                position += word.Length;
                continue;
            }

            if (char.IsAsciiLetterOrDigit(c))
            {
                var start = position;
                while (position < input.Length &&
                       char.IsAsciiLetterOrDigit(input[position]) &&
                       MatchWord(input, position) is null)
                {
                    position++;
                }

                tokens.Add(ReadLiteral(input[start..position], defaultRadix, maxLiteral, bits));
            }
            else if (IsTwoCharOperator(input, position))
            {
                tokens.Add(new ProgrammerToken(ProgrammerTokenKind.Operator, input.Substring(position, 2)));
                position += 2;
            }
            else if (SingleCharOperators.Contains(c))
            {
                tokens.Add(new ProgrammerToken(ProgrammerTokenKind.Operator, c.ToString()));
                position++;
            }
            else if (TryMapUnicodeBitwise(c, out var mapped))
            {
                tokens.Add(new ProgrammerToken(ProgrammerTokenKind.Operator, mapped));
                position++;
            }
            else if (c == '(')
            {
                tokens.Add(new ProgrammerToken(ProgrammerTokenKind.LeftParen, "("));
                position++;
            }
            else if (c == ')')
            {
                tokens.Add(new ProgrammerToken(ProgrammerTokenKind.RightParen, ")"));
                position++;
            }
            else
            {
                throw new FormatException($"Unexpected character '{c}'.");
            }
        }

        tokens.Add(new ProgrammerToken(ProgrammerTokenKind.End));
        return tokens;
    }

    private static bool TryMapUnicodeBitwise(char c, out string op)
    {
        op = c switch
        {
            '∧' => "AND",
            '∨' => "OR",
            '⊕' => "XOR",
            '↑' => "NAND",
            '↓' => "NOR",
            '¬' => "NOT",
            _ => ""
        };
        return op.Length > 0;
    }

    // Returns the word that starts at this position, in uppercase, or null.
    private static string? MatchWord(string input, int position)
    {
        foreach (var word in Words)
        {
            if (position + word.Length <= input.Length &&
                string.Compare(input, position, word, 0, word.Length,
                               StringComparison.OrdinalIgnoreCase) == 0)
            {
                return word;
            }
        }

        return null;
    }

    private static bool IsTwoCharOperator(string input, int position)
    {
        if (position + 1 >= input.Length)
        {
            return false;
        }

        var pair = input.Substring(position, 2);
        return pair == "<<" || pair == ">>";
    }

    private static ProgrammerToken ReadLiteral(string text, int defaultRadix, BigInteger maxLiteral, int bits)
    {
        var radix = defaultRadix;
        var digits = text;

        if (text.Length >= 2 &&
            text[0] == '0' &&
            PrefixRadix.TryGetValue(char.ToLowerInvariant(text[1]), out var prefixRadix))
        {
            if (text.Length == 2)
            {
                throw new FormatException($"No digits after '{text}' prefix.");
            }

            radix = prefixRadix;
            digits = text[2..];
        }

        BigInteger value = 0;
        foreach (var c in digits)
        {
            var digit = DigitValue(c);
            if (digit < 0 || digit >= radix)
            {
                throw new FormatException($"'{c}' is not a valid digit in base {radix}.");
            }

            value = value * radix + digit;
        }

        if (value > maxLiteral)
        {
            throw new FormatException($"Value '{text}' exceeds {bits} bits.");
        }

        return new ProgrammerToken(ProgrammerTokenKind.Number, text, value);
    }

    // 0-9 map to 0-9, A-F (any case) map to 10-15, anything else is -1.
    private static int DigitValue(char c)
    {
        if (char.IsAsciiDigit(c))
        {
            return c - '0';
        }

        if (char.IsAsciiLetter(c))
        {
            return char.ToUpperInvariant(c) - 'A' + 10;
        }

        return -1;
    }
}
