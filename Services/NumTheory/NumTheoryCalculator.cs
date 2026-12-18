using CSculator.Services;

namespace CSculator.Services.NumTheory;

public sealed class NumTheoryCalculator : INumTheoryCalculator
{
    private readonly NumTheoryTokenizer _tokenizer = new();

    public string Evaluate(string expression) => EvaluateWithSteps(expression).Result;

    public NumTheoryResult EvaluateWithSteps(string expression)
    {
        try
        {
            var tokens = _tokenizer.Tokenize(expression);
            var steps = new List<string>();
            var result = new NumTheoryParser(tokens, steps).Parse();
            return new(result, steps);
        }
        catch (FormatException)
        {
            return new(Calculator.InvalidExpressionMessage, []);
        }
        catch (ArgumentException ex)
        {
            return new(ex.Message, []);
        }
    }
}