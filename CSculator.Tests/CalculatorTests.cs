using System.Globalization;
using CSculator.Services;
using CSculator.Services.Library;
using CSculator.Services.Parsing;
using Xunit;

namespace CSculator.Tests;

public class CalculatorTests
{
    private readonly ICalculator _calculator =
        new Calculator(new Tokenizer(), new StandardMathLibrary());

    [Theory]
    [InlineData("2 + 3", "5")]
    [InlineData("10 - 4", "6")]
    [InlineData("3 * 4", "12")]
    [InlineData("15 / 3", "5")]
    [InlineData("2 ^ 10", "1024")]
    public void Basic_operators_return_expected_result(string expression, string expected)
    {
        Assert.Equal(expected, _calculator.Evaluate(expression));
    }

    [Theory]
    [InlineData("2 + 3 * 4", "14")]      // * binds tighter than +
    [InlineData("(2 + 3) * 4", "20")]    // parentheses override precedence
    [InlineData("2 ^ 3 ^ 2", "512")]     // ^ is right-associative: 2^(3^2)
    [InlineData("-2 ^ 2", "-4")]         // unary minus applies after ^
    [InlineData("10 - 4 - 3", "3")]      // - is left-associative
    [InlineData("8 / 4 / 2", "1")]       // / is left-associative
    public void Operator_precedence_and_associativity(string expression, string expected)
    {
        Assert.Equal(expected, _calculator.Evaluate(expression));
    }

    [Theory]
    [InlineData("  2   +  3  ", "5")]     // extra whitespace is ignored
    [InlineData("2×3", "6")]             // Unicode multiplication sign
    [InlineData("8÷2", "4")]             // Unicode division sign
    [InlineData("5−2", "3")]             // Unicode minus sign
    [InlineData("1.5 + 2.25", "3.75")]   // decimals
    [InlineData("1E3", "1000")]          // scientific notation
    [InlineData("2E-2", "0.02")]
    public void Input_formats_are_accepted(string expression, string expected)
    {
        Assert.Equal(expected, _calculator.Evaluate(expression));
    }

    [Theory]
    [InlineData("abs(-7)", "7")]
    [InlineData("abs(3 - 10)", "7")]
    [InlineData("√(16)", "4")]
    [InlineData("√(16) + abs(-2)", "6")]
    public void Functions_are_evaluated(string expression, string expected)
    {
        Assert.Equal(expected, _calculator.Evaluate(expression));
    }

    [Fact]
    public void Constants_are_evaluated()
    {
        Assert.Equal(Math.PI.ToString(CultureInfo.InvariantCulture), _calculator.Evaluate("π"));
        Assert.Equal(Math.E.ToString(CultureInfo.InvariantCulture), _calculator.Evaluate("e"));
    }

    [Theory]
    [InlineData("1 / 0", Calculator.DivideByZeroMessage)]
    [InlineData("5 / (2 - 2)", Calculator.DivideByZeroMessage)]
    [InlineData("√(-1)", Calculator.UndefinedMessage)]
    public void Invalid_math_returns_error_message(string expression, string expected)
    {
        Assert.Equal(expected, _calculator.Evaluate(expression));
    }

    [Theory]
    [InlineData("sqrt(16)")]     // only √ is defined, not sqrt
    [InlineData("")]
    [InlineData("2 +")]          // missing operand
    [InlineData("2 + * 3")]      // two operators in a row
    [InlineData("(2 + 3")]       // unclosed parenthesis
    [InlineData("2 + 3)")]       // extra closing parenthesis
    [InlineData("abc")]          // unknown name
    [InlineData("2 $ 3")]        // unexpected character
    [InlineData("1.2.3")]        // malformed number
    [InlineData("1E")]           // exponent with no digits
    [InlineData("abs 5")]        // function without parentheses
    public void Malformed_input_returns_invalid_expression(string expression)
    {
        Assert.Equal(Calculator.InvalidExpressionMessage, _calculator.Evaluate(expression));
    }
}