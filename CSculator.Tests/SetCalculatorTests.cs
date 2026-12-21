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

    [Fact]
    public void Client_variables_and_explicit_universe_complement_work()
    {
        var vars = new Dictionary<string, string?>
        {
            ["A"] = "{1,2}",
            ["B"] = "{2,3}",
            ["U"] = "{1,2,3,4}"
        };

        Assert.Equal("{1,2,3}", _calculator.Evaluate("A∪B", vars));
        Assert.Equal("{3,4}", _calculator.Evaluate("A'", vars));
        Assert.Equal("{3,4}", _calculator.Evaluate("A′", vars));
        Assert.Equal("{1,2,3,4}", _calculator.Evaluate("U", vars));
    }

    [Fact]
    public void Universe_defaults_to_union_of_vars_and_expression_when_undefined()
    {
        var vars = new Dictionary<string, string?>
        {
            ["A"] = "{1,2}",
            ["B"] = "{3}"
        };

        Assert.Equal("{3,4}", _calculator.Evaluate("A' ∩ {3,4}", vars));
    }

    [Fact]
    public void Complement_without_definable_universe_returns_error()
    {
        var result = _calculator.Evaluate("∅'");

        Assert.Contains("Universal set U", result);
    }

    [Theory]
    [InlineData("n({1,2,{3}})", "3")]
    [InlineData("n(∅)", "0")]
    [InlineData("P({1,2})", "{{},{1},{2},{1,2}}")]
    [InlineData("P(∅)", "{{}}")]
    public void Cardinality_and_power_set_work(string expression, string expected)
    {
        Assert.Equal(expected, _calculator.Evaluate(expression));
    }

    [Fact]
    public void Power_set_above_10_elements_returns_clear_error()
    {
        var result = _calculator.Evaluate("P({1,2,3,4,5,6,7,8,9,10,11})");

        Assert.Contains("10 elements", result);
    }
}
