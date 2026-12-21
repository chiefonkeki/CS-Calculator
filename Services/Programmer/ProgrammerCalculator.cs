using System.Numerics;
using CSculator.Services.Library;

namespace CSculator.Services.Programmer;

/// <summary>Coordinates tokenizing, parsing, and formatting for the unified base/programmer mode.</summary>
public sealed class ProgrammerCalculator : IProgrammerCalculator
{
    private static readonly int[] SupportedBits = [4, 8, 16, 32, 64];

    private static readonly Dictionary<string, int> RadixByMode = new(StringComparer.OrdinalIgnoreCase)
    {
        [CalculatorModes.Base] = 10,
        [CalculatorModes.Decimal] = 10,
        [CalculatorModes.Binary] = 2,
        [CalculatorModes.Octal] = 8,
        [CalculatorModes.Hexadecimal] = 16,
    };

    private readonly ProgrammerTokenizer _tokenizer = new();

    public ProgrammerResult Evaluate(
        string expression,
        string mode = CalculatorModes.Base,
        int bits = 64,
        bool signed = true)
    {
        if (!RadixByMode.TryGetValue(mode, out var radix))
        {
            throw new ArgumentException($"Unknown base mode '{mode}'.", nameof(mode));
        }

        if (!SupportedBits.Contains(bits))
        {
            throw new ArgumentOutOfRangeException(nameof(bits), "Bit length must be 4, 8, 16, 32, or 64.");
        }

        var normalizedMode = mode.ToLowerInvariant();
        var resultKey = normalizedMode == CalculatorModes.Base ? CalculatorModes.Decimal : normalizedMode;

        try
        {
            var tokens = _tokenizer.Tokenize(expression, radix, bits);
            var steps = new List<string>();
            var value = new ProgrammerParser(tokens, steps, bits, signed).Parse();
            var bases = ToAllBases(value);

            var mask = (BigInteger.One << bits) - 1;
            var pattern = value & mask;
            var bitLabel = $"{bits}-bit {(signed ? "signed" : "unsigned")}";
            steps.Add($"Result ({bitLabel}): Decimal: {bases["dec"]} | Bin: {bases["bin"]} | Oct: {bases["oct"]} | Hex: {bases["hex"]}");
            if (value < 0)
            {
                steps.Add($"Two's complement ({bits}-bit): 0b{BaseConverter.ToBase(pattern, 2).PadLeft(bits, '0')} | 0x{BaseConverter.ToBase(pattern, 16)}");
            }

            return new ProgrammerResult(bases[resultKey], bases, steps);
        }
        catch (DivideByZeroException)
        {
            return Failure("Cannot divide by zero");
        }
        catch (OverflowException)
        {
            return Failure("Overflow");
        }
        catch (FormatException ex)
        {
            return Failure(ex.Message);
        }
    }

    private static Dictionary<string, string> ToAllBases(BigInteger value) => new()
    {
        ["dec"] = BaseConverter.ToBase(value, 10),
        ["bin"] = BaseConverter.ToBase(value, 2),
        ["oct"] = BaseConverter.ToBase(value, 8),
        ["hex"] = BaseConverter.ToBase(value, 16),
    };

    private static ProgrammerResult Failure(string message) => new(message, null);
}
