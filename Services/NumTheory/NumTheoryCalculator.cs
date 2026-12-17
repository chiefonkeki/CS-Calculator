using CSculator.Services;

namespace CSculator.Services.NumTheory;

public sealed class NumTheoryCalculator : INumTheoryCalculator
{
    private readonly NumTheoryTokenizer _tokenizer = new();

    public string Evaluate(string expression)
    {
        try
        {
            var tokens = _tokenizer.Tokenize(expression);
            return new NumTheoryParser(tokens).Parse();
        }
        catch (FormatException)
        {
            return Calculator.InvalidExpressionMessage;
        }
        catch (ArgumentException ex)
        {
            return ex.Message;
        }
    }
}