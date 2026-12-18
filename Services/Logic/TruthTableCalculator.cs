namespace CSculator.Services.Logic;

public sealed record TruthTable(IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<string>> Rows);

public sealed record TruthTableResult(TruthTable? Table, string? Error);

public interface ITruthTableCalculator
{
    TruthTableResult Build(string expression);
}

public sealed class TruthTableCalculator : ITruthTableCalculator
{
    public TruthTableResult Build(string expression)
    {
        if (expression.Length > LogicCalculator.MaxLength)
        {
            return new(null, $"Expression is too long (max {LogicCalculator.MaxLength} characters).");
        }

        try
        {
            var names = LogicParser.FindVariables(expression);
            var rows = new List<IReadOnlyList<string>>();

            // Count from 0 to 2^n - 1; each bit of the row number is one variable.
            for (var row = 0; row < 1 << names.Count; row++)
            {
                var values = new Dictionary<string, bool>();

                for (var i = 0; i < names.Count; i++)
                {
                    values[names[i]] = (row & (1 << (names.Count - 1 - i))) != 0;
                }

                var result = new LogicParser(expression, values).Parse();
                rows.Add([.. names.Select(name => Bit(values[name])), Bit(result)]);
            }

            return new(new TruthTable([.. names, "Result"], rows), null);
        }
        catch (FormatException ex)
        {
            return new(null, ex.Message);
        }
    }

    private static string Bit(bool value) => value ? "1" : "0";
}