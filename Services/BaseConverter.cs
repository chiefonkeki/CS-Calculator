using System.Numerics;
using System.Text;
using CSculator.Models;

namespace CSculator.Services;

public static class BaseConverter
{
    private const string Digits = "0123456789ABCDEF";

    public static CalcResult Convert(string input, int fromBase, int toBase, int bitLength = 8, bool signed = false)
    {
        var result = new CalcResult();
        input = (input ?? "").Trim().ToUpperInvariant();

        if (bitLength < 1 || bitLength > 64)
        {
            result.Error = "Bit length must be between 1 and 64.";
            return result;
        }

        var error = Validate(input, fromBase);
        if (error != null)
        {
            result.Error = error;
            return result;
        }

        // Parse exactly, no floating point
        var negative = input.StartsWith('-');
        var digits = negative ? input[1..] : input;
        BigInteger value = BigInteger.Zero;
        foreach (var c in digits)
        {
            value = value * fromBase + Digits.IndexOf(c);
        }
        if (negative) value = -value;

        var terms = digits.Select((c, i) => $"{Digits.IndexOf(c)}×{fromBase}^{digits.Length - 1 - i}");
        result.Steps.Add($"{(negative ? "-" : "")}{digits} (base {fromBase}) = {string.Join(" + ", terms)} = {value} in decimal.");

        // Apply bit length
        var modulus = BigInteger.One << bitLength;
        var min = signed ? -(modulus >> 1) : BigInteger.Zero;
        var max = signed ? (modulus >> 1) - 1 : modulus - 1;
        result.Steps.Add($"Using {bitLength} bits ({(signed ? "signed" : "unsigned")}): allowed range is {min} to {max}.");

        if (value < min || value > max)
        {
            result.Overflow = true;
            result.Steps.Add($"{value} does not fit in {bitLength} bits, so it is truncated.");
        }
        else if (value < 0)
        {
            result.Steps.Add($"Negative values use two's complement: {value} + {modulus} = {value + modulus}.");
        }

        var pattern = value & (modulus - 1); // the actual bit pattern stored

        // Convert to the target base
        string text;
        if (toBase == 10)
        {
            var shown = signed && pattern >= (modulus >> 1) ? pattern - modulus : pattern;
            text = shown.ToString();
        }
        else
        {
            text = ToBase(pattern, toBase, result.Steps);
            if (toBase == 2) text = text.PadLeft(bitLength, '0');
        }

        result.Value = text;
        result.Steps.Add($"Result: {text} (base {toBase}).");
        return result;
    }

    private static string ToBase(BigInteger n, int b, List<string> steps)
    {
        if (n.IsZero) return "0";

        var sb = new StringBuilder();
        var q = n;
        while (q > 0)
        {
            var r = (int)(q % b);
            steps.Add($"{q} ÷ {b} = {q / b} remainder {Digits[r]}");
            sb.Insert(0, Digits[r]);
            q /= b;
        }

        steps.Add($"Read the remainders from last to first: {sb}");
        return sb.ToString();
    }

    private static string? Validate(string input, int fromBase)
    {
        if (fromBase is not (2 or 8 or 10 or 16)) return "Unsupported number base.";
        if (input.Length == 0) return "Enter a value first.";

        var digits = input;
        if (input.StartsWith('-'))
        {
            if (fromBase != 10) return "A minus sign is only allowed for decimal input.";
            digits = input[1..];
            if (digits.Length == 0) return "Enter digits after the minus sign.";
        }

        foreach (var c in digits)
        {
            var index = Digits.IndexOf(c);
            if (index < 0 || index >= fromBase)
            {
                return fromBase == 2
                    ? "Binary accepts only 0 and 1."
                    : $"Base {fromBase} accepts only digits {Digits[0]} to {Digits[fromBase - 1]}.";
            }
        }

        return null;
    }

    // Matches CalculatorEngine.Evaluate: always returns a string for the UI
    public static string ConvertToString(string input, int fromBase, int toBase, int bitLength = 8, bool signed = false)
    {
        var result = Convert(input, fromBase, toBase, bitLength, signed);
        return result.IsValid ? result.Value : result.Error!;
    }
}