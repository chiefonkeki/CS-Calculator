using CSculator.Services.Parsing;

namespace CSculator.Services.Discrete;

public sealed class DiscreteTokenizer
{
    public IReadOnlyList<Token> Tokenize(string input)
    {
        var tokens = new List<Token>();
        var position = 0;

        while (position < input.Length)
        {
            var c = input[position];

            if (char.IsWhiteSpace(c))
            {
                position++;
                continue;
            }

            if (char.IsAsciiDigit(c) || c == '.')
            {
                tokens.Add(new Token(TokenKind.Number, ReadNumber(input, ref position)));
                continue;
            }

            if (char.IsLetter(c))
            {
                var start = position;
                while (position < input.Length && char.IsLetter(input[position]))
                {
                    position++;
                }

                var word = input[start..position].ToLowerInvariant();

                // The log₂ button sends "log2(".
                if (word == "log" && position < input.Length && input[position] == '2')
                {
                    word = "log2";
                    position++;
                }

                tokens.Add(word == "mod"
                    ? new Token(TokenKind.Operator, "mod")
                    : new Token(TokenKind.Name, word));
                continue;
            }

            tokens.Add(ReadSymbol(c));
            position++;
        }

        tokens.Add(new Token(TokenKind.End));
        return tokens;
    }

    // digits, an optional decimal point, and an optional exponent (the Exp button sends "E").
    private static string ReadNumber(string input, ref int position)
    {
        var start = position;
        SkipDigits(input, ref position);

        if (position < input.Length && input[position] == '.')
        {
            position++;
            SkipDigits(input, ref position);
        }

        if (position < input.Length && input[position] is 'E' or 'e')
        {
            var next = position + 1;

            if (next < input.Length && input[next] is '+' or '-' or '−')
            {
                next++;
            }

            if (next < input.Length && char.IsAsciiDigit(input[next]))
            {
                position = next;
                SkipDigits(input, ref position);
            }
        }

        return input[start..position].Replace('−', '-');
    }

    private static void SkipDigits(string input, ref int position)
    {
        while (position < input.Length && char.IsAsciiDigit(input[position]))
        {
            position++;
        }
    }

    private static Token ReadSymbol(char c) => c switch
    {
        '(' => new Token(TokenKind.LeftParen, "("),
        ')' => new Token(TokenKind.RightParen, ")"),
        ',' => new Token(TokenKind.Comma, ","),
        '+' => new Token(TokenKind.Operator, "+"),
        '-' or '−' => new Token(TokenKind.Operator, "-"),
        '*' or '×' => new Token(TokenKind.Operator, "*"),
        '/' or '÷' => new Token(TokenKind.Operator, "/"),
        '!' => new Token(TokenKind.Operator, "!"),
        '^' => new Token(TokenKind.Operator, "^"),
        '√' => new Token(TokenKind.Name, "sqrt"),
        _ => throw new FormatException($"Unexpected character '{c}'.")
    };
}