namespace CSculator.Services;

public record ProgrammerResult(string Result, Dictionary<string, string>? Bases);

public static class ProgrammerMode
{
    private const int BitLength = 32;   // no bit-length setting in the UI yet
    private const bool Signed = true;

    private static readonly Dictionary<string, int> BaseNumbers = new()
    {
        ["hex"] = 16, ["dec"] = 10, ["oct"] = 8, ["bin"] = 2
    };

    public static ProgrammerResult Evaluate(string expression, string numberBase)
    {
        expression = expression.Trim().Replace('−', '-');
        if (expression.Length == 0) return new("0", new Dictionary<string, string>());

        if (!BaseNumbers.TryGetValue(numberBase, out var fromBase))
            return new("Invalid base", new Dictionary<string, string>());

        var bases = new Dictionary<string, string>();
        foreach (var (name, toBase) in BaseNumbers)
        {
            var r = BaseConverter.Convert(expression, fromBase, toBase, BitLength, Signed);
            if (!r.IsValid) return new(r.Error!, new Dictionary<string, string>());

            var text = r.Value.TrimStart('0');       // drop padding zeros for display
            bases[name] = text.Length == 0 ? "0" : text;
        }

        return new(bases[numberBase], bases);
    }
}