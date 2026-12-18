using System.Globalization;

namespace CSculator.Services.Parsing;

public interface ITokenizer
{
    IReadOnlyList<Token> Tokenize(string input);
}

/// <summary>Turns raw text into tokens. It knows nothing about math.</summary>
public sealed class Tokenizer : ITokenizer
{
    // Unicode symbols are mapped to the ASCII operator they mean.
    private static readonly Dictionary<char, string> OperatorSymbols = new()
    {
        ['+'] = "+",
        ['-'] = "-",
        ['−'] = "-",
        ['*'] = "*",
        ['×'] = "*",
        ['/'] = "/",
        ['÷'] = "/",
        ['^'] = "^",
    };

    public IReadOnlyList<Token> Tokenize(string input)
    {
        var tokens = new List<Token>();
        var position = 0;

        while (true)
        {
            position = ScanWhile(input, position, char.IsWhiteSpace);

            if (position == input.Length)
            {
                tokens.Add(new Token(TokenKind.End));
                return tokens;
            }

            var (token, next) = ReadToken(input, position);
            tokens.Add(token);
            position = next;
        }
    }

    private static (Token Token, int Next) ReadToken(string input, int start)
    {
        var c = input[start];

        if (IsDigitOrDot(c))
        {
            return ReadNumber(input, start);
        }

        if (IsNameStart(c))
        {
            return ReadName(input, start);
        }

        if (OperatorSymbols.TryGetValue(c, out var op))
        {
            return (new Token(TokenKind.Operator, op), start + 1);
        }

        return c switch
        {
            '(' => (new Token(TokenKind.LeftParen, "("), start + 1),
            ')' => (new Token(TokenKind.RightParen, ")"), start + 1),
            ',' => (new Token(TokenKind.Comma, ","), start + 1),
            _ => throw new FormatException($"Unexpected character '{c}'.")
        };
    }

    private static (Token Token, int Next) ReadNumber(string input, int start)
    {
        var end = ScanWhile(input, start, IsDigitOrDot);
        var hasDigit = input[start..end].Any(char.IsAsciiDigit);

        if (end < input.Length && input[end] == 'E')
        {
            end = ReadExponent(input, end + 1);
        }

        var text = input[start..end];
        if (!hasDigit ||
            !double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            throw new FormatException($"Invalid number '{text}'.");
        }

        return (new Token(TokenKind.Number, Value: value), end);
    }

    // Reads the part after 'E': an optional sign, then at least one digit.
    private static int ReadExponent(string input, int position)
    {
        if (position < input.Length && (input[position] == '+' || input[position] == '-'))
        {
            position++;
        }

        var digitsStart = position;
        position = ScanWhile(input, position, char.IsAsciiDigit);

        if (position == digitsStart)
        {
            throw new FormatException("Exponent has no digits.");
        }

        return position;
    }

    // Names are words like "abs" or "e". The symbols √ and π stand alone.
    private static (Token Token, int Next) ReadName(string input, int start)
    {
        var end = IsSymbolName(input[start])
            ? start + 1
            : ScanWhile(input, start, char.IsLetter);

        return (new Token(TokenKind.Name, input[start..end]), end);
    }

    private static int ScanWhile(string input, int position, Func<char, bool> condition)
    {
        while (position < input.Length && condition(input[position]))
        {
            position++;
        }

        return position;
    }

    private static bool IsDigitOrDot(char c) => char.IsAsciiDigit(c) || c == '.';

    private static bool IsSymbolName(char c) => c is 'π' or '√';

    private static bool IsNameStart(char c) => char.IsLetter(c) || IsSymbolName(c);
}