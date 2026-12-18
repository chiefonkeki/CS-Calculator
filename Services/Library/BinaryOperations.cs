namespace CSculator.Services.Library;

/// <summary>Integer operations on two arguments. Each one checks that its inputs are whole numbers.</summary>
public static class BinaryOperations
{
    /// <summary>Remainder after division. The result takes the sign of the dividend, as in C#.</summary>
    public static double Mod(double a, double n)
    {
        RequireWhole(a, n);
        if (n == 0)
        {
            throw new DivideByZeroException();
        }

        return a % n;
    }

    public static double Gcd(double a, double b)
    {
        RequireWhole(a, b);

        var x = Math.Abs((long)a);
        var y = Math.Abs((long)b);

        while (y != 0)
        {
            (x, y) = (y, x % y);
        }

        return x;
    }

    public static double Lcm(double a, double b)
    {
        RequireWhole(a, b);

        var x = (long)a;
        var y = (long)b;

        if (x == 0 || y == 0)
        {
            return 0;
        }

        return Math.Abs(x / (long)Gcd(x, y) * y);
    }

    /// <summary>Number of ways to choose r items from n, written nCr.</summary>
    public static double Combinations(double n, double r)
    {
        RequireWhole(n, r);

        if (r < 0 || r > n)
        {
            return 0;
        }

        double result = 1;
        for (var i = 1; i <= r; i++)
        {
            result = result * (n - r + i) / i;
        }

        return Math.Round(result);
    }

    /// <summary>
    /// Logarithm of x in the given base, written logb(base, x). Rounded to 12 decimals
    /// so that logb(2, 8) gives exactly 3 instead of 2.9999999999999996.
    /// Returns NaN for invalid inputs, which the calculator reports as "Undefined".
    /// </summary>
    public static double LogBase(double b, double x)
    {
        if (b <= 0 || b == 1 || x <= 0)
        {
            return double.NaN;
        }

        return Math.Round(Math.Log(x) / Math.Log(b), 12, MidpointRounding.AwayFromZero);
    }

    private static void RequireWhole(params double[] values)
    {
        foreach (var value in values)
        {
            if (value != Math.Floor(value))
            {
                throw new FormatException("This operation needs whole numbers.");
            }
        }
    }
}