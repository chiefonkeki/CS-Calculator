using System.Globalization;
using CSculator.Services.Library;
using CSculator.Services.Parsing;

namespace CSculator.Services;

public interface ICalculator
{
    string Evaluate(string expression);
}

/// <summary>Coordinates tokenizing, parsing, and formatting the result.</summary>
public sealed class Calculator(ITokenizer tokenizer, IMathLibrary library) : ICalculator
{
    public const string DivideByZeroMessage = "Cannot divide by zero";
    public const string InvalidExpressionMessage = "Invalid expression";
    public const string UndefinedMessage = "Undefined";

    public string Evaluate(string expression)
    {
        try
        {
            var tokens = tokenizer.Tokenize(expression);
            var value = new Parser(tokens, library).Parse();

            return double.IsFinite(value)
                ? value.ToString(CultureInfo.InvariantCulture)
                : UndefinedMessage;
        }
        catch (DivideByZeroException)
        {
            return DivideByZeroMessage;
        }
        catch (FormatException)
        {
            return InvalidExpressionMessage;
        }
    }
}