using CSculator.Services.Parsing;

namespace CSculator.Services.Sets;

public sealed class SetCalculator(SetMemory memory) : ISetCalculator
{
    private readonly SetTokenizer _tokenizer = new();

    public string Evaluate(string expression)
    {
        try
        {
            var tokens = _tokenizer.Tokenize(expression);
            return new SetParser(tokens, memory).Parse();
        }
        catch (FormatException ex) when (ex.Message.StartsWith("Undefined set"))
        {
            return ex.Message;
        }
        catch (FormatException)
        {
            return "Invalid expression";
        }
    }
}