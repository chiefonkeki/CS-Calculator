using System.Globalization;
using System.Numerics;

namespace CSculator.Services.Discrete;

/// <summary>A number that is either an exact whole number or a decimal.
/// Whole numbers stay exact; decimals use double (about 15 digits).</summary>
public readonly struct DiscreteValue
{
    private const double MaxExactDouble = 9007199254740992; // 2^53

    private readonly BigInteger _whole;
    private readonly double _fraction;

    private DiscreteValue(BigInteger whole, double fraction, bool isWhole)
    {
        _whole = whole;
        _fraction = fraction;
        IsWhole = isWhole;
    }

    public bool IsWhole { get; }

    public static DiscreteValue Whole(BigInteger value) => new(value, 0, true);

    public static DiscreteValue FromDouble(double value)
    {
        if (!double.IsFinite(value))
        {
            throw new DiscreteMathException("Result is too large.");
        }

        // Treat tiny rounding noise (7.999999999999999) as a whole number.
        var nearest = Math.Round(value);
        var isWhole = Math.Abs(nearest) <= MaxExactDouble
            && Math.Abs(value - nearest) <= Math.Abs(nearest) * 1e-14;

        return isWhole ? Whole(new BigInteger(nearest)) : new(default, value, false);
    }

    public double ToDouble() => IsWhole ? (double)_whole : _fraction;

    public BigInteger RequireWhole(string what) =>
        IsWhole ? _whole : throw new DiscreteMathException($"{what} needs a whole number.");

    public override string ToString() => IsWhole
        ? _whole.ToString(CultureInfo.InvariantCulture)
        : _fraction.ToString("G15", CultureInfo.InvariantCulture);
}