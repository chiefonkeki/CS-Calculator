using System.Numerics;
using System.Text;

namespace CSculator.Services.Library;

/// <summary>Converts whole numbers to and from text in bases 2 through 16.</summary>
public static class BaseConverter
{
    private const string Digits = "0123456789ABCDEF";

    /// <summary>
    /// Writes a value in the given base. Negative values get a leading minus sign,
    /// so -5 in binary is "-101".
    /// </summary>
    public static string ToBase(long value, int radix) => ToBase((BigInteger)value, radix);

    /// <summary>
    /// Writes an arbitrary-precision integer in the given base. Negative values get a leading minus sign.
    /// </summary>
    public static string ToBase(BigInteger value, int radix)
    {
        ValidateRadix(radix);

        if (value == 0)
        {
            return "0";
        }

        var negative = value < 0;
        var magnitude = negative ? -value : value;
        var text = new StringBuilder();

        while (magnitude > 0)
        {
            text.Insert(0, Digits[(int)(magnitude % radix)]);
            magnitude /= radix;
        }

        if (negative)
        {
            text.Insert(0, '-');
        }

        return text.ToString();
    }

    /// <summary>Reads text in the given base. A leading minus sign is allowed. Letters may be any case.</summary>
    public static long FromBase(string text, int radix)
    {
        ValidateRadix(radix);

        var negative = text.StartsWith('-');
        var digits = negative ? text[1..] : text;

        if (digits.Length == 0)
        {
            throw new FormatException("No digits to convert.");
        }

        long value = 0;
        foreach (var c in digits.ToUpperInvariant())
        {
            var digit = Digits.IndexOf(c);
            if (digit < 0 || digit >= radix)
            {
                throw new FormatException($"'{c}' is not a valid digit in base {radix}.");
            }

            value = checked(value * radix + digit);
        }

        return negative ? -value : value;
    }

    private static void ValidateRadix(int radix)
    {
        if (radix < 2 || radix > 16)
        {
            throw new ArgumentOutOfRangeException(nameof(radix), "Radix must be between 2 and 16.");
        }
    }
}
