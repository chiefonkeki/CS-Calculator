using CSculator.Services;
using CSculator.Services.Sets;
using Xunit;

namespace CSculator.Tests;

public class SetCalculatorTests
{
    private readonly ISetCalculator _calculator = new SetCalculator(new SetMemory());

    [Theory]
    [InlineData("{1, 2, 3} ∪ {3, 4}", "{1, 2, 3, 4}")]
    [InlineData("{1, 2, 3} ∩ {2, 3, 5}", "{2, 3}")]
    [InlineData("{1, 2, 3} \\ {2}", "{1, 3}")]
    [InlineData("{1, 2} ⊂ {1, 2, 3}", "True")]
    [InlineData("{1, 4} ⊂ {1, 2, 3}", "False")]
    [InlineData("{}", "∅")]
    [InlineData("{1, 1, -2}", "{-2, 1}")]           // duplicates removed, sorted
    [InlineData("({1, 2} ∪ {3}) ∩ {2, 3}", "{2, 3}")] // parentheses
    public void Set_expressions_return_expected_result(string expression, string expected)
    {
        Assert.Equal(expected, _calculator.Evaluate(expression));
    }

    [Theory]
    [InlineData("{1, 2 ∪ {3}")]   // unclosed brace
    [InlineData("{a, b}")]        // elements must be numbers
    [InlineData("{1, 2} ∪")]      // missing right operand
    [InlineData("1 ∪ 2")]         // numbers are not sets
    public void Malformed_set_input_returns_invalid_expression(string expression)
    {
        Assert.Equal(Calculator.InvalidExpressionMessage, _calculator.Evaluate(expression));
    }
}