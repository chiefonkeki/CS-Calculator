namespace CSculator.Services.Logic;

public sealed record BooleanResult(string Result, TruthTable? Table = null, string? Error = null);

public interface IBooleanCalculator
{
    BooleanResult Simplify(string expression);
    BooleanResult Canonical(string expression);
    BooleanResult Equivalent(string expressions);
}

public sealed class BooleanCalculator : IBooleanCalculator
{
    public BooleanResult Simplify(string expression) => Run(expression, () =>
    {
        var names = LogicParser.FindVariables(expression);
        var outputs = Outputs(expression, names);

        return new BooleanResult(BooleanMinimizer.Minimize(names, outputs));
    });

    public BooleanResult Canonical(string expression) => Run(expression, () =>
    {
        var names = LogicParser.FindVariables(expression);
        var outputs = Outputs(expression, names);
        var minterms = Enumerable.Range(0, outputs.Length).Where(row => outputs[row]).ToList();
        var maxterms = Enumerable.Range(0, outputs.Length).Where(row => !outputs[row]).ToList();
        var allBits = outputs.Length - 1;

        var sop = minterms.Count == 0 ? "0" : BooleanMinimizer.SumOfProducts(
            names, minterms.Select(row => (Mask: allBits, Value: row)).ToList());
        var pos = maxterms.Count == 0 ? "1" : BooleanMinimizer.ProductOfSums(names, maxterms);

        var table = new TruthTable(
            ["Form", "Expression"],
            [
                ["SOP", sop],
                ["POS", pos],
                ["Minterms", $"Σm({string.Join(", ", minterms)})"],
                ["Maxterms", $"ΠM({string.Join(", ", maxterms)})"],
            ]);

        return new BooleanResult("SOP and POS", table);
    });

    // Takes two expressions separated by a comma.
    public BooleanResult Equivalent(string expressions) => Run(expressions, () =>
    {
        var parts = expressions.Split(',');

        if (parts.Length != 2)
        {
            throw new FormatException("Enter two expressions separated by a comma.");
        }

        var names = LogicParser.FindVariables(parts[0])
            .Union(LogicParser.FindVariables(parts[1]))
            .Order()
            .ToList();
        var first = Outputs(parts[0], names);
        var second = Outputs(parts[1], names);

        for (var row = 0; row < first.Length; row++)
        {
            if (first[row] != second[row])
            {
                var values = Values(names, row);
                var example = string.Join(", ", names.Select(n => $"{n}={(values[n] ? 1 : 0)}"));

                return new BooleanResult(
                    names.Count == 0 ? "Not equivalent" : $"Not equivalent at {example}");
            }
        }

        return new BooleanResult("Equivalent");
    });

    private static BooleanResult Run(string input, Func<BooleanResult> work)
    {
        if (input.Length > LogicCalculator.MaxLength)
        {
            return new("", Error: $"Expression is too long (max {LogicCalculator.MaxLength} characters).");
        }

        try
        {
            return work();
        }
        catch (FormatException ex)
        {
            return new("", Error: ex.Message);
        }
    }

    // The expression's output for every row, counted up from all 0s.
    private static bool[] Outputs(string expression, IReadOnlyList<string> names) =>
        Enumerable.Range(0, 1 << names.Count)
            .Select(row => new LogicParser(expression, Values(names, row)).Parse())
            .ToArray();

    private static Dictionary<string, bool> Values(IReadOnlyList<string> names, int row) =>
        names.Select((name, i) => (name, value: (row & (1 << (names.Count - 1 - i))) != 0))
            .ToDictionary(pair => pair.name, pair => pair.value);
}