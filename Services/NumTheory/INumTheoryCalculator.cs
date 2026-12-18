namespace CSculator.Services.NumTheory;

public sealed record NumTheoryResult(string Result, IReadOnlyList<string> Steps);

public interface INumTheoryCalculator
{
    string Evaluate(string expression);
    NumTheoryResult EvaluateWithSteps(string expression);
}