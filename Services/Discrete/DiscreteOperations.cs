using System.Numerics;

namespace CSculator.Services.Discrete;

public static class DiscreteOperations
{
    public const int MaxInput = 1000;

    public static BigInteger Factorial(BigInteger n)
    {
        var count = RequireInRange(n, "Factorial");
        var result = BigInteger.One;

        for (var i = 2; i <= count; i++)
        {
            result *= i;
        }

        return result;
    }

    public static BigInteger Fibonacci(BigInteger n)
    {
        var count = RequireInRange(n, "Fibonacci");
        BigInteger previous = BigInteger.Zero;
        BigInteger current = BigInteger.One;

        for (var i = 0; i < count; i++)
        {
            (previous, current) = (current, previous + current);
        }

        return previous;
    }

    public static BigInteger Permutations(BigInteger n, BigInteger r)
    {
        var (total, chosen) = RequireNandR(n, r);
        var result = BigInteger.One;

        for (var i = total - chosen + 1; i <= total; i++)
        {
            result *= i;
        }

        return result;
    }

    public static BigInteger Combinations(BigInteger n, BigInteger r)
    {
        var (total, chosen) = RequireNandR(n, r);
        var k = Math.Min(chosen, total - chosen);
        var result = BigInteger.One;

        for (var i = 1; i <= k; i++)
        {
            result = result * (total - k + i) / i;
        }

        return result;
    }

    public static BigInteger Gcd(BigInteger a, BigInteger b) => BigInteger.GreatestCommonDivisor(a, b);

    public static BigInteger Lcm(BigInteger a, BigInteger b)
    {
        if (a.IsZero || b.IsZero)
        {
            return BigInteger.Zero;
        }

        return BigInteger.Abs(a / Gcd(a, b) * b);
    }

    public static BigInteger Mod(BigInteger a, BigInteger m)
    {
        if (m.IsZero)
        {
            throw new DivideByZeroException();
        }

        var size = BigInteger.Abs(m);
        var remainder = BigInteger.Remainder(a, size);
        return remainder.Sign < 0 ? remainder + size : remainder;
    }

    public static BigInteger Power(BigInteger value, BigInteger exponent)
    {
        var count = RequireInRange(exponent, "Exponent");
        return BigInteger.Pow(value, count);
    }
        public static BigInteger IntegerDivide(BigInteger a, BigInteger b)
    {
        if (b.IsZero)
        {
            throw new DivideByZeroException();
        }

        return BigInteger.Divide(a, b);
    }

    private static int RequireInRange(BigInteger n, string what)
    {
        if (n.Sign < 0)
        {
            throw new DiscreteMathException($"{what} needs a non-negative whole number.");
        }

        if (n > MaxInput)
        {
            throw new DiscreteMathException($"{what} input is too large (max {MaxInput}).");
        }

        return (int)n;
    }

    private static (int N, int R) RequireNandR(BigInteger n, BigInteger r)
    {
        var total = RequireInRange(n, "n");
        var chosen = RequireInRange(r, "r");

        if (chosen > total)
        {
            throw new DiscreteMathException("r cannot be greater than n.");
        }

        return (total, chosen);
    }
}