using CSculator.Services.Sets;
using Xunit;

namespace CSculator.Tests;

public class SetCalculatorTests
{
    private readonly ISetCalculator _calculator = new SetCalculator(new SetMemory());

    [Theory]
    [InlineData("{1,2,3}∪{1,2,3,5}", "{1,2,3,5}")]
    [InlineData("{1,2,3}∩{2,3,4}", "{2,3}")]
    [InlineData("{1,2,3}∖{1}", "{2,3}")]
    [InlineData("{1,2,3}\\{2}", "{1,3}")]
    [InlineData("{1,2}Δ{2,3}", "{1,3}")]
    [InlineData("{1,2}∆{2,3}", "{1,3}")]
    [InlineData("{1,2,3}∪{∅}", "{1,2,3,{}}")]
    [InlineData("{1,2,3}∪{Ø}", "{1,2,3,{}}")]
    [InlineData("{1,2,3}∪∅", "{1,2,3}")]
    [InlineData("{1,2,3}∪Ø", "{1,2,3}")]
    [InlineData("{{1},{2}}∩{{1}}", "{{1}}")]
    [InlineData("{1}⊂{1,2}", "True")]
    [InlineData("{1,4}⊂{1,2,3}", "False")]
    [InlineData("{}", "∅")]
    [InlineData("∅", "∅")]
    [InlineData("Ø", "∅")]
    [InlineData("{1, 1, -2}", "{-2,1}")]
    [InlineData("({1, 2} ∪ {3}) ∩ {2, 3}", "{2,3}")]
    public void Set_expressions_return_expected_result(string expression, string expected)
    {
        Assert.Equal(expected, _calculator.Evaluate(expression));
    }

    [Theory]
    [InlineData("{1,2,3}U{1,2,3,5}")]
    [InlineData("{1,2,3")]
    [InlineData("{1, 2 ∪ {3}")]
    [InlineData("{a, b}")]
    [InlineData("{1, 2} ∪")]
    [InlineData("1 ∪ 2")]
    public void Malformed_set_input_returns_parser_error_message(string expression)
    {
        var result = _calculator.Evaluate(expression);

        Assert.NotEqual("Invalid expression", result);
        Assert.False(string.IsNullOrWhiteSpace(result));
        Assert.DoesNotContain("{1,2,3,5}", result);
    }
}
