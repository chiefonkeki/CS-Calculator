namespace CSculator.Services.Logic;

/// <summary>
/// Evaluates logic expressions on 0 and 1. Precedence, highest first:
/// NOT, then AND/NAND, XOR/XNOR, OR/NOR, → (right-associative), ↔.
/// </summary>
public sealed class LogicParser
{
    private readonly List<string> _tokens;
    private readonly IReadOnlyDictionary<string, bool>? _variables;
    private int _position;

    // Logic Gates passes no variables. Truth Table passes one value per letter.
    public LogicParser(string expression, IReadOnlyDictionary<string, bool>? variables = null)
    {
        _tokens = Tokenize(expression);
        _variables = variables;
    }

    /// <summary>The variables (A to D) used in an expression, in alphabetical order.</summary>
    public static IReadOnlyList<string> FindVariables(string expression) =>
        Tokenize(expression)
            .Where(token => token is "A" or "B" or "C" or "D")
            .Distinct()
            .Order()
            .ToList();

    private string Current => _position < _tokens.Count ? _tokens[_position] : "";

    public bool Parse()
    {
        var value = ParseEquivalence();

        if (_position < _tokens.Count)
        {
            throw Invalid();
        }

        return value;
    }

    private bool ParseEquivalence()
    {
        var value = ParseImplication();

        while (TryConsume("↔"))
        {
            value = value == ParseImplication();
        }

        return value;
    }

    private bool ParseImplication()
    {
        var value = ParseOr();

        if (TryConsume("→"))
        {
            var then = ParseImplication();
            return !value || then;
        }

        return value;
    }

    // In the loops below, "|", "&" and "^" always read the right side,
    // so no part of the expression is skipped.
    private bool ParseOr()
    {
        var value = ParseXor();

        while (true)
        {
            if (TryConsume("OR"))
            {
                value |= ParseXor();
            }
            else if (TryConsume("NOR"))
            {
                value = !(value | ParseXor());
            }
            else
            {
                return value;
            }
        }
    }

    private bool ParseXor()
    {
        var value = ParseAnd();

        while (true)
        {
            if (TryConsume("XOR"))
            {
                value ^= ParseAnd();
            }
            else if (TryConsume("XNOR"))
            {
                value = !(value ^ ParseAnd());
            }
            else
            {
                return value;
            }
        }
    }

    private bool ParseAnd()
    {
        var value = ParseNot();

        while (true)
        {
            if (TryConsume("AND"))
            {
                value &= ParseNot();
            }
            else if (TryConsume("NAND"))
            {
                value = !(value & ParseNot());
            }
            else
            {
                return value;
            }
        }
    }

    private bool ParseNot() => TryConsume("NOT") ? !ParseNot() : ParseValue();

    private bool ParseValue()
    {
        if (TryConsume("0"))
        {
            return false;
        }

        if (TryConsume("1"))
        {
            return true;
        }

        if (_variables is not null && _variables.TryGetValue(Current, out var variable))
        {
            _position++;
            return variable;
        }

        if (TryConsume("("))
        {
            var inner = ParseEquivalence();

            if (!TryConsume(")"))
            {
                throw new FormatException("Missing ')'.");
            }

            return inner;
        }

        throw Invalid();
    }

    private bool TryConsume(string token)
    {
        if (Current != token)
        {
            return false;
        }

        _position++;
        return true;
    }

    private static List<string> Tokenize(string input)
    {
        var tokens = new List<string>();
        var position = 0;

        while (position < input.Length)
        {
            var c = input[position];

            if (char.IsWhiteSpace(c))
            {
                position++;
            }
            else if (char.IsAsciiLetter(c))
            {
                var start = position;

                while (position < input.Length && char.IsAsciiLetter(input[position]))
                {
                    position++;
                }

                tokens.Add(input[start..position].ToUpperInvariant());
            }
            else if (char.IsAsciiDigit(c))
            {
                if (c is not ('0' or '1'))
                {
                    throw new FormatException("Logic Gates accepts only 0 and 1.");
                }

                tokens.Add(c.ToString());
                position++;
            }
            else if (c is '(' or ')' or '→' or '↔')
            {
                tokens.Add(c.ToString());
                position++;
            }
            else
            {
                throw Invalid();
            }
        }

        return tokens;
    }

    private static FormatException Invalid() => new(Calculator.InvalidExpressionMessage);
}