using System.Globalization;
using CSculator.Services.Parsing;

namespace CSculator.Services.Sets;

/// <summary>Turns a set expression into tokens. Like the main Tokenizer, it knows nothing about set math.</summary>
public sealed class SetTokenizer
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

            // Check special Unicode symbols before char.IsLetter, because Ø (U+00D8) and Δ (U+0394) are letters.
            if (c is '∅' or 'Ø')
            {
                tokens.Add(new Token(TokenKind.Name, "∅"));
                position++;
                continue;
            }

            if (c is 'Δ' or '∆')
            {
                tokens.Add(new Token(TokenKind.Operator, "Δ"));
                position++;
                continue;
            }

            if (char.IsAsciiDigit(c) || c == '.')
            {
                var start = position;
                while (position < input.Length &&
                       (char.IsAsciiDigit(input[position]) || input[position] == '.'))
                {
                    position++;
                }

                var text = input[start..position];
                if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
                {
                    throw new FormatException($"Invalid number '{text}'.");
                }

                tokens.Add(new Token(TokenKind.Number, text, value));
                continue;
            }

            if (char.IsLetter(c))
            {
                var start = position;
                while (position < input.Length && char.IsLetterOrDigit(input[position]))
                {
                    position++;
                }

                tokens.Add(new Token(TokenKind.Name, input[start..position]));
                continue;
            }

            tokens.Add(ReadSymbol(c));
            position++;
        }

        tokens.Add(new Token(TokenKind.End));
        return tokens;
    }

    private static Token ReadSymbol(char c) => c switch
    {
        '{' => new Token(TokenKind.LeftBrace, "{"),
        '}' => new Token(TokenKind.RightBrace, "}"),
        ',' => new Token(TokenKind.Comma, ","),
        '(' => new Token(TokenKind.LeftParen, "("),
        ')' => new Token(TokenKind.RightParen, ")"),
        '=' => new Token(TokenKind.Operator, "="),
        '-' or '−' => new Token(TokenKind.Operator, "-"),
        '\'' or '′' => new Token(TokenKind.Operator, "′"),
        '\\' or '∖' => new Token(TokenKind.Operator, "\\"),
        '∪' or '∩' or '⊂' or '⊆' => new Token(TokenKind.Operator, c.ToString()),
        _ => throw new FormatException($"Unexpected character '{c}'.")
    };
}
