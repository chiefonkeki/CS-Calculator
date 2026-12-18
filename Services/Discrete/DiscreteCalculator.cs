namespace CSculator.Services.Discrete;

public sealed record DiscreteResult(string Result, IReadOnlyList<string> Steps);

public interface IDiscreteCalculator
{
    string Evaluate(string expression);
    DiscreteResult EvaluateWithSteps(string expression);
}

public sealed class DiscreteCalculator : IDiscreteCalculator
{
    private readonly DiscreteTokenizer _tokenizer = new();

    public string Evaluate(string expression) => EvaluateWithSteps(expression).Result;

    public DiscreteResult EvaluateWithSteps(string expression)
    {
        try
        {
            var tokens = _tokenizer.Tokenize(expression);
            var steps = new List<string>();
            var value = new DiscreteParser(tokens, steps).Parse();
            return new(value.ToString(), steps);
        }
        catch (DivideByZeroException)
        {
            return new(Calculator.DivideByZeroMessage, []);
        }
        catch (DiscreteMathException ex)
        {
            return new(ex.Message, []);
        }
        catch (FormatException)
        {
            return new(Calculator.InvalidExpressionMessage, []);
        }
    }
}