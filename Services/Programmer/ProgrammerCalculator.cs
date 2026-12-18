using CSculator.Services.Library;

namespace CSculator.Services.Programmer;

/// <summary>Coordinates tokenizing, parsing, and formatting for the base modes.</summary>
public sealed class ProgrammerCalculator : IProgrammerCalculator
{
    private static readonly Dictionary<string, int> RadixByMode = new()
    {
        ["dec"] = 10,
        ["bin"] = 2,
        ["oct"] = 8,
        ["hex"] = 16,
    };

    private readonly ProgrammerTokenizer _tokenizer = new();

    public ProgrammerResult Evaluate(string expression, string mode)
    {
        if (!RadixByMode.TryGetValue(mode, out var radix))
        {
            throw new ArgumentException($"Unknown base mode '{mode}'.", nameof(mode));
        }

        try
        {
            var tokens = _tokenizer.Tokenize(expression, radix);
            var steps = new List<string>();
            var value = new ProgrammerParser(tokens, steps).Parse();
            var bases = ToAllBases(value);

            steps.Add($"Decimal: {bases["dec"]} | Bin: {bases["bin"]} | Oct: {bases["oct"]} | Hex: {bases["hex"]}");

            return new ProgrammerResult(bases[mode], bases, steps);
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
            // The message names the bad digit or token, which is more useful than a generic one.
            return Failure(ex.Message);
        }
    }

    private static Dictionary<string, string> ToAllBases(long value) => new()
    {
        ["dec"] = BaseConverter.ToBase(value, 10),
        ["bin"] = BaseConverter.ToBase(value, 2),
        ["oct"] = BaseConverter.ToBase(value, 8),
        ["hex"] = BaseConverter.ToBase(value, 16),
    };

    private static ProgrammerResult Failure(string message) => new(message, null);
}