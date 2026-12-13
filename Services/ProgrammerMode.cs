using System.Globalization;
using System.Numerics;

namespace CSculator.Services;

public record ProgrammerResult(string Result, Dictionary<string, string>? Bases);

public static class ProgrammerMode
{
    private static readonly Dictionary<string, int> BaseNumbers = new()
    {
        ["hex"] = 16, ["dec"] = 10, ["oct"] = 8, ["bin"] = 2
    };

    public static ProgrammerResult Evaluate(string expression, string numberBase)
    {
        if (string.IsNullOrWhiteSpace(expression)) return new("0", new Dictionary<string, string>());
        if (!BaseNumbers.TryGetValue(numberBase, out var fromBase)) return Fail("Invalid base");

        BigInteger value;
        try
        {
            value = ProgrammerExpression.Evaluate(expression, fromBase);
        }
        catch (DivideByZeroException)
        {
            return Fail("Cannot divide by zero");
        }
        catch (FormatException ex)
        {
            return Fail(ex.Message);
        }

        // Show the answer in all four bases
        var decimalText = value.ToString(CultureInfo.InvariantCulture);
        var bases = new Dictionary<string, string>();
        foreach (var (name, toBase) in BaseNumbers)
        {
            var r = BaseConverter.Convert(decimalText, 10, toBase, BitwiseOperations.BitLength, signed: true);
            if (!r.IsValid) return Fail(r.Error!);

            var text = r.Value.TrimStart('0');
            bases[name] = text.Length == 0 ? "0" : text;
        }

        return new(bases[numberBase], bases);
    }

    private static ProgrammerResult Fail(string message) =>
        new(message, new Dictionary<string, string>());
}