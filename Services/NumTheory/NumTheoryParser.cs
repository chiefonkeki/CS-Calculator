using CSculator.Services.Parsing;

namespace CSculator.Services.NumTheory;

public sealed class NumTheoryParser
{
    private readonly List<Token> _tokens;
    private readonly List<string>? _steps;

    public NumTheoryParser(List<Token> tokens, List<string>? steps = null)
    {
        _tokens = tokens;
        _steps = steps;
    }

    public string Parse()
    {
        if (_tokens.Count == 0)
            throw new FormatException("Empty expression.");

        // Infix form: a mod m
        if (_tokens.Count == 3 &&
            _tokens[0].Type == TokenType.Number &&
            _tokens[1].Type == TokenType.Identifier && _tokens[1].Text == "mod" &&
            _tokens[2].Type == TokenType.Number)
        {
            var infixArgs = new List<long>
            {
                long.Parse(_tokens[0].Text),
                long.Parse(_tokens[2].Text)
            };
            return NumTheoryOperations.Execute("mod", infixArgs, _steps).ToString();
        }

        // Function form: name(arg, arg, ...)
        if (_tokens.Count < 3 ||
            _tokens[0].Type != TokenType.Identifier ||
            _tokens[1].Type != TokenType.LParen ||
            _tokens[^1].Type != TokenType.RParen)
            throw new FormatException("Expected a form like gcd(12, 18) or 17 mod 5.");

        var args = new List<long>();
        int pos = 2, end = _tokens.Count - 1;

        while (pos < end)
        {
            if (_tokens[pos].Type != TokenType.Number)
                throw new FormatException("Expected a number.");
            args.Add(long.Parse(_tokens[pos].Text));
            pos++;

            if (pos < end)
            {
                if (_tokens[pos].Type != TokenType.Comma)
                    throw new FormatException("Expected a comma between arguments.");
                pos++;
                if (pos == end)
                    throw new FormatException("Trailing comma.");
            }
        }

        return NumTheoryOperations.Execute(_tokens[0].Text, args, _steps).ToString();
    }
}