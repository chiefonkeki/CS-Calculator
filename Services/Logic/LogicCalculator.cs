namespace CSculator.Services.Logic;

public interface ILogicCalculator
{
    string Evaluate(string expression);
}

public sealed class LogicCalculator : ILogicCalculator
{
    // Very long input could overflow the stack in a recursive parser.
    public const int MaxLength = 500;

    public string Evaluate(string expression)
    {
        if (expression.Length > MaxLength)
        {
            return $"Expression is too long (max {MaxLength} characters).";
        }

        try
        {
            return new LogicParser(expression).Parse() ? "1" : "0";
        }
        catch (FormatException ex)
        {
            return ex.Message;
        }
    }
}