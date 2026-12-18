namespace CSculator.Services.Logic;

public sealed record LogicResult(string Result, IReadOnlyList<string> Steps);

public interface ILogicCalculator
{
    string Evaluate(string expression);
    LogicResult EvaluateWithSteps(string expression);
}

public sealed class LogicCalculator : ILogicCalculator
{
    // Very long input could overflow the stack in a recursive parser.
    public const int MaxLength = 500;

    public string Evaluate(string expression) => EvaluateWithSteps(expression).Result;

    public LogicResult EvaluateWithSteps(string expression)
    {
        if (expression.Length > MaxLength)
        {
            return new($"Expression is too long (max {MaxLength} characters).", []);
        }

        try
        {
            var steps = new List<string>();
            var result = new LogicParser(expression, steps: steps).Parse() ? "1" : "0";
            return new(result, steps);
        }
        catch (FormatException ex)
        {
            return new(ex.Message, []);
        }
    }
}