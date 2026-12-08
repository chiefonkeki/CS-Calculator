using System.Globalization;

namespace CSculator.Services;

public static class CalculatorEngine
{
    public static string Evaluate(string expression, string mode, string angle, string numberBase)
    {
        var normalizedExpression = expression
            .Replace('×', '*')
            .Replace('÷', '/')
            .Replace('−', '-');

        try
        {
            var tokens = Tokenize(normalizedExpression);
            var result = new ArithmeticParser(tokens).Parse();
            return result.ToString(CultureInfo.InvariantCulture);
        }
        catch (DivideByZeroException)
        {
            return "Cannot divide by zero";
        }
        catch (FormatException)
        {
            return "Invalid expression";
        }
    }

    private static List<Token> Tokenize(string expression)
    {
        var tokens = new List<Token>();
        var position = 0;

        while (position < expression.Length)
        {
            var current = expression[position];
            if (char.IsWhiteSpace(current))
            {
                position++;
                continue;
            }

            if (current >= '0' && current <= '9' || current == '.')
            {
                var start = position;
                var hasDigits = false;

                while (position < expression.Length &&
                       ((expression[position] >= '0' && expression[position] <= '9') ||
                        expression[position] == '.'))
                {
                    hasDigits |= expression[position] >= '0' && expression[position] <= '9';
                    position++;
                }

                if (position < expression.Length && expression[position] == 'E')
                {
                    position++;
                    if (position < expression.Length && expression[position] is '+' or '-')
                    {
                        position++;
                    }

                    var exponentStart = position;
                    while (position < expression.Length &&
                           expression[position] >= '0' && expression[position] <= '9')
                    {
                        position++;
                    }

                    if (position == exponentStart)
                    {
                        throw new FormatException();
                    }
                }

                if (!hasDigits ||
                    !double.TryParse(
                        expression.AsSpan(start, position - start),
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out var number))
                {
                    throw new FormatException();
                }

                tokens.Add(new Token(TokenType.Number, number));
                continue;
            }

            if (expression.AsSpan(position).StartsWith("abs", StringComparison.Ordinal))
            {
                tokens.Add(new Token(TokenType.Absolute));
                position += 3;
                continue;
            }

            var type = current switch
            {
                '+' => TokenType.Plus,
                '-' => TokenType.Minus,
                '*' => TokenType.Multiply,
                '/' => TokenType.Divide,
                '^' => TokenType.Power,
                '(' => TokenType.LeftParenthesis,
                ')' => TokenType.RightParenthesis,
                '√' => TokenType.SquareRoot,
                'e' => TokenType.E,
                'π' => TokenType.Pi,
                _ => throw new FormatException()
            };

            tokens.Add(new Token(type));
            position++;
        }

        tokens.Add(new Token(TokenType.End));
        return tokens;
    }

    private enum TokenType
    {
        Number,
        Plus,
        Minus,
        Multiply,
        Divide,
        Power,
        Absolute,
        SquareRoot,
        E,
        Pi,
        LeftParenthesis,
        RightParenthesis,
        End
    }

    private readonly record struct Token(TokenType Type, double Value = 0);

    private sealed class ArithmeticParser(IReadOnlyList<Token> tokens)
    {
        private int _position;

        public double Parse()
        {
            var result = ParseExpression();

            if (Current.Type != TokenType.End)
            {
                throw new FormatException();
            }

            return result;
        }

        private double ParseExpression()
        {
            var value = ParseTerm();

            while (true)
            {
                if (Match(TokenType.Plus))
                {
                    value += ParseTerm();
                }
                else if (Match(TokenType.Minus))
                {
                    value -= ParseTerm();
                }
                else
                {
                    return value;
                }
            }
        }

        private double ParseTerm()
        {
            var value = ParseUnary();

            while (true)
            {
                if (Match(TokenType.Multiply))
                {
                    value *= ParseUnary();
                }
                else if (Match(TokenType.Divide))
                {
                    var divisor = ParseUnary();
                    if (divisor == 0)
                    {
                        throw new DivideByZeroException();
                    }

                    value /= divisor;
                }
                else
                {
                    return value;
                }
            }
        }

        private double ParseUnary()
        {
            if (Match(TokenType.Plus))
            {
                return ParseUnary();
            }

            if (Match(TokenType.Minus))
            {
                return -ParseUnary();
            }

            return ParsePower();
        }

        private double ParsePower()
        {
            var value = ParsePrimary();
            return Match(TokenType.Power) ? Math.Pow(value, ParseUnary()) : value;
        }

        private double ParsePrimary()
        {
            if (Match(TokenType.LeftParenthesis))
            {
                var value = ParseExpression();
                if (!Match(TokenType.RightParenthesis))
                {
                    throw new FormatException();
                }

                return value;
            }

            if (Match(TokenType.Absolute))
            {
                return Math.Abs(ParseFunctionArgument());
            }

            if (Match(TokenType.SquareRoot))
            {
                return Math.Sqrt(ParseFunctionArgument());
            }

            if (Match(TokenType.E))
            {
                return Math.E;
            }

            if (Match(TokenType.Pi))
            {
                return Math.PI;
            }

            if (Current.Type != TokenType.Number)
            {
                throw new FormatException();
            }

            return tokens[_position++].Value;
        }

        private double ParseFunctionArgument()
        {
            if (!Match(TokenType.LeftParenthesis))
            {
                throw new FormatException();
            }

            var value = ParseExpression();
            if (!Match(TokenType.RightParenthesis))
            {
                throw new FormatException();
            }

            return value;
        }

        private bool Match(TokenType type)
        {
            if (Current.Type != type)
            {
                return false;
            }

            _position++;
            return true;
        }

        private Token Current => tokens[_position];
    }
}