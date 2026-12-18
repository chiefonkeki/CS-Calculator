using System.Globalization;
using System.Numerics;
using CSculator.Services.Parsing;

namespace CSculator.Services.Discrete;

public sealed class DiscreteParser
{
    private readonly IReadOnlyList<Token> _tokens;
    private readonly List<string>? _steps;
    private int _position;

    public DiscreteParser(IReadOnlyList<Token> tokens, List<string>? steps = null)
    {
        _tokens = tokens;
        _steps = steps;
    }

    private Token Current => _tokens[_position];

    public DiscreteValue Parse()
    {
        var value = ParseSum();
        Expect(TokenKind.End);
        return value;
    }

    private DiscreteValue ParseSum()
    {
        var value = ParseProduct();

        while (true)
        {
            if (TryConsumeOperator("+"))
            {
                var right = ParseProduct();
                var result = Combine(value, right, (a, b) => a + b, (a, b) => a + b);
                Log(value, "+", right, result);
                value = result;
            }
            else if (TryConsumeOperator("-"))
            {
                var right = ParseProduct();
                var result = Combine(value, right, (a, b) => a - b, (a, b) => a - b);
                Log(value, "-", right, result);
                value = result;
            }
            else
            {
                return value;
            }
        }
    }

    private DiscreteValue ParseProduct()
    {
        var value = ParseUnary();

        while (true)
        {
            if (TryConsumeOperator("*"))
            {
                var right = ParseUnary();
                var result = Combine(value, right, (a, b) => a * b, (a, b) => a * b);
                Log(value, "*", right, result);
                value = result;
            }
            else if (TryConsumeOperator("/"))
            {
                var right = ParseUnary();
                var result = Divide(value, right);
                Log(value, "/", right, result);
                value = result;
            }
            else if (TryConsumeOperator("mod"))
            {
                var divisor = ParseUnary();
                var result = DiscreteValue.Whole(DiscreteOperations.Mod(
                    value.RequireWhole("mod"), divisor.RequireWhole("mod")));
                Log(value, "mod", divisor, result);
                value = result;
            }
            else
            {
                return value;
            }
        }
    }

    private DiscreteValue ParseUnary()
    {
        if (TryConsumeOperator("+"))
        {
            return ParseUnary();
        }

        if (TryConsumeOperator("-"))
        {
            return Combine(DiscreteValue.Whole(0), ParseUnary(), (a, b) => a - b, (a, b) => a - b);
        }

        return ParsePower();
    }

    // power := postfix ('^' unary)?   (right-associative)
    private DiscreteValue ParsePower()
    {
        var value = ParsePostfix();

        if (!TryConsumeOperator("^"))
        {
            return value;
        }

        var exponent = ParseUnary();
        var result = Power(value, exponent);
        Log(value, "^", exponent, result);
        return result;
    }

    private DiscreteValue ParsePostfix()
    {
        var value = ParseValue();

        while (TryConsumeOperator("!"))
        {
            var result = DiscreteValue.Whole(DiscreteOperations.Factorial(value.RequireWhole("Factorial")));
            _steps?.Add($"{value}! = {result}");
            value = result;
        }

        return value;
    }

    private DiscreteValue ParseValue()
    {
        var token = Current;

        if (token.Kind == TokenKind.Number)
        {
            _position++;
            return ParseNumber(token.Text!);
        }

        if (token.Kind == TokenKind.LeftParen)
        {
            _position++;
            var inner = ParseSum();
            Expect(TokenKind.RightParen);
            return inner;
        }

        if (token.Kind == TokenKind.Name)
        {
            _position++;
            return ParseCall(token.Text);
        }

        throw new FormatException("Expected a number, name, or '('.");
    }

    // call := name '(' sum (',' sum)* ')'
    private DiscreteValue ParseCall(string name)
    {
        Expect(TokenKind.LeftParen);
        var args = new List<DiscreteValue> { ParseSum() };

        while (Current.Kind == TokenKind.Comma)
        {
            _position++;
            args.Add(ParseSum());
        }

        Expect(TokenKind.RightParen);
        var result = Apply(name, args);
        _steps?.Add($"{name}({string.Join(", ", args)}) = {result}");
        return result;
    }

    private void Log(DiscreteValue left, string op, DiscreteValue right, DiscreteValue result) =>
        _steps?.Add($"{left} {op} {right} = {result}");

    private static DiscreteValue Apply(string name, List<DiscreteValue> args)
    {
        // Whole-number argument i, for the functions that do not accept decimals.
        BigInteger Int(int i) => args[i].RequireWhole(name);

        switch (name)
        {
            case "fact":
                RequireCount(name, args, 1);
                return DiscreteValue.Whole(DiscreteOperations.Factorial(Int(0)));
            case "fib":
                RequireCount(name, args, 1);
                return DiscreteValue.Whole(DiscreteOperations.Fibonacci(Int(0)));
            case "ncr":
                RequireCount(name, args, 2);
                return DiscreteValue.Whole(DiscreteOperations.Combinations(Int(0), Int(1)));
            case "npr":
                RequireCount(name, args, 2);
                return DiscreteValue.Whole(DiscreteOperations.Permutations(Int(0), Int(1)));
            case "gcd":
                RequireAtLeastTwo(name, args);
                return DiscreteValue.Whole(
                    args.Select(a => a.RequireWhole(name)).Aggregate(DiscreteOperations.Gcd));
            case "lcm":
                RequireAtLeastTwo(name, args);
                return DiscreteValue.Whole(
                    args.Select(a => a.RequireWhole(name)).Aggregate(DiscreteOperations.Lcm));
            case "abs":
                RequireCount(name, args, 1);
                return args[0].IsWhole
                    ? DiscreteValue.Whole(BigInteger.Abs(Int(0)))
                    : DiscreteValue.FromDouble(Math.Abs(args[0].ToDouble()));
            case "floor":
                RequireCount(name, args, 1);
                return args[0].IsWhole ? args[0] : DiscreteValue.FromDouble(Math.Floor(args[0].ToDouble()));
            case "ceil":
                RequireCount(name, args, 1);
                return args[0].IsWhole ? args[0] : DiscreteValue.FromDouble(Math.Ceiling(args[0].ToDouble()));
            case "sqrt":
                RequireCount(name, args, 1);

                if (args[0].ToDouble() < 0)
                {
                    throw new DiscreteMathException("√ needs a non-negative number.");
                }

                return DiscreteValue.FromDouble(Math.Sqrt(args[0].ToDouble()));
            case "log2":
                RequireCount(name, args, 1);

                if (args[0].ToDouble() <= 0)
                {
                    throw new DiscreteMathException("log₂ needs a positive number.");
                }

                return DiscreteValue.FromDouble(Math.Log2(args[0].ToDouble()));
            default:
                throw new FormatException($"Unknown name '{name}'.");
        }
    }

    private static DiscreteValue ParseNumber(string text) =>
        text.All(char.IsAsciiDigit)
            ? DiscreteValue.Whole(BigInteger.Parse(text, CultureInfo.InvariantCulture))
            : DiscreteValue.FromDouble(double.Parse(text, CultureInfo.InvariantCulture));

    // Exact when both sides are whole numbers, decimal otherwise.
    private static DiscreteValue Combine(
        DiscreteValue a,
        DiscreteValue b,
        Func<BigInteger, BigInteger, BigInteger> whole,
        Func<double, double, double> fraction) =>
        a.IsWhole && b.IsWhole
            ? DiscreteValue.Whole(whole(a.RequireWhole("This"), b.RequireWhole("This")))
            : DiscreteValue.FromDouble(fraction(a.ToDouble(), b.ToDouble()));

    // Exact when whole numbers divide evenly, decimal otherwise (7 ÷ 2 = 3.5).
    private static DiscreteValue Divide(DiscreteValue a, DiscreteValue b)
    {
        if (b.ToDouble() == 0)
        {
            throw new DivideByZeroException();
        }

        if (a.IsWhole && b.IsWhole)
        {
            var quotient = BigInteger.DivRem(
                a.RequireWhole("÷"), b.RequireWhole("÷"), out var remainder);

            if (remainder.IsZero)
            {
                return DiscreteValue.Whole(quotient);
            }
        }

        return DiscreteValue.FromDouble(a.ToDouble() / b.ToDouble());
    }

    private static DiscreteValue Power(DiscreteValue value, DiscreteValue exponent)
    {
        if (value.IsWhole && exponent.IsWhole && exponent.ToDouble() >= 0)
        {
            var whole = value.RequireWhole("Power");

            // Stop huge results before they freeze the server.
            if ((double)whole.GetBitLength() * exponent.ToDouble() > 100_000)
            {
                throw new DiscreteMathException("Result is too large.");
            }

            return DiscreteValue.Whole(
                DiscreteOperations.Power(whole, exponent.RequireWhole("Exponent")));
        }

        if (value.ToDouble() == 0 && exponent.ToDouble() < 0)
        {
            throw new DivideByZeroException();
        }

        var result = Math.Pow(value.ToDouble(), exponent.ToDouble());

        return double.IsNaN(result)
            ? throw new DiscreteMathException("That power has no real result.")
            : DiscreteValue.FromDouble(result);
    }

    private static void RequireCount(string name, List<DiscreteValue> args, int count)
    {
        if (args.Count != count)
        {
            throw new DiscreteMathException($"{name} needs {count} value{(count == 1 ? "" : "s")}.");
        }
    }

    private static void RequireAtLeastTwo(string name, List<DiscreteValue> args)
    {
        if (args.Count < 2)
        {
            throw new DiscreteMathException($"{name} needs at least 2 values.");
        }
    }

    private void Expect(TokenKind kind)
    {
        if (Current.Kind != kind)
        {
            throw new FormatException($"Expected {kind} but found {Current.Kind}.");
        }

        _position++;
    }

    private bool TryConsumeOperator(string op)
    {
        if (Current.Kind != TokenKind.Operator || Current.Text != op)
        {
            return false;
        }

        _position++;
        return true;
    }
}