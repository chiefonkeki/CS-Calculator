using CSculator.Services.Parsing;
using System.Globalization;

namespace CSculator.Services.NumTheory;

public enum TokenType { Number, Identifier, LParen, RParen, Comma }

public record Token(TokenType Type, string Text);

public sealed class NumTheoryTokenizer
{
    public List<Token> Tokenize(string input)
    {
        var tokens = new List<Token>();
        int i = 0;

        while (i < input.Length)
        {
            char c = input[i];

            if (char.IsWhiteSpace(c)) { i++; continue; }

            if (char.IsDigit(c) ||
                (c == '-' && i + 1 < input.Length && char.IsDigit(input[i + 1]) && CanStartNumber(tokens)))
            {
                int start = i++;
                while (i < input.Length && char.IsDigit(input[i])) i++;
                tokens.Add(new Token(TokenType.Number, input[start..i]));
            }
            else if (char.IsLetter(c))
            {
                int start = i;
                while (i < input.Length && char.IsLetter(input[i])) i++;
                tokens.Add(new Token(TokenType.Identifier, input[start..i].ToLower()));
            }
            else if (c == '(') { tokens.Add(new Token(TokenType.LParen, "(")); i++; }
            else if (c == ')') { tokens.Add(new Token(TokenType.RParen, ")")); i++; }
            else if (c == ',') { tokens.Add(new Token(TokenType.Comma, ",")); i++; }
            else throw new FormatException($"Unexpected character '{c}'.");
        }

        return tokens;
    }

    // A '-' is a negative sign only at the start or after ( , or a name
    private static bool CanStartNumber(List<Token> t) =>
        t.Count == 0 || t[^1].Type is TokenType.LParen or TokenType.Comma or TokenType.Identifier;
}