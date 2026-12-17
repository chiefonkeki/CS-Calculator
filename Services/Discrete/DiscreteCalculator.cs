namespace CSculator.Services.Discrete;

public interface IDiscreteCalculator
{
    string Evaluate(string expression);
}

public sealed class DiscreteCalculator : IDiscreteCalculator
{
    private readonly DiscreteTokenizer _tokenizer = new();

    public string Evaluate(string expression)
    {
        try
        {
            var tokens = _tokenizer.Tokenize(expression);
            var value = new DiscreteParser(tokens).Parse();
            return value.ToString();
        }
        catch (DivideByZeroException)
        {
            return Calculator.DivideByZeroMessage;
        }
        catch (DiscreteMathException ex)
        {
            return ex.Message;
        }
        catch (FormatException)
        {
            return Calculator.InvalidExpressionMessage;
        }
    }
}