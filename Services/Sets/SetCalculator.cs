using CSculator.Services;
using CSculator.Services.Parsing;

namespace CSculator.Services.Sets;

public sealed class SetCalculator : ISetCalculator
{
    private readonly SetTokenizer _tokenizer = new();

    public string Evaluate(string expression)
    {
        try
        {
            var tokens = _tokenizer.Tokenize(expression);
            return new SetParser(tokens).Parse();
        }
        catch (FormatException)
        {
            return Calculator.InvalidExpressionMessage;
        }
    }
}