using CSculator.Services.Logic;
using Xunit;

namespace CSculator.Tests;

public class BooleanCalculatorTests
{
    private readonly BooleanCalculator _calculator = new();

    [Theory]
    [InlineData("(A AND B) OR (A AND NOT B)", "A")]
    [InlineData("A OR B", "A OR B")]
    [InlineData("A → B", "NOT A OR B")]
    [InlineData("A XOR B", "(NOT A AND B) OR (A AND NOT B)")]
    [InlineData("(A AND B) OR (NOT A AND C) OR (B AND C)", "(A AND B) OR (NOT A AND C)")]
    [InlineData("A OR NOT A", "1")]
    [InlineData("A AND NOT A", "0")]
    public void Simplify_GivesShortestSumOfProducts(string input, string expected)
    {
        Assert.Equal(expected, _calculator.Simplify(input).Result);
    }

    [Fact]
    public void Canonical_GivesBothForms()
    {
        var rows = _calculator.Canonical("A → B").Table!.Rows;

        Assert.Equal("(NOT A AND NOT B) OR (NOT A AND B) OR (A AND B)", rows[0][1]);
        Assert.Equal("NOT A OR B", rows[1][1]);
        Assert.Equal("Σm(0, 1, 3)", rows[2][1]);
        Assert.Equal("ΠM(2)", rows[3][1]);
    }

    [Theory]
    [InlineData("A → B, NOT A OR B", "Equivalent")]
    [InlineData("A AND B, A OR B", "Not equivalent at A=0, B=1")]
    public void Equivalent_ComparesTwoExpressions(string input, string expected)
    {
        Assert.Equal(expected, _calculator.Equivalent(input).Result);
    }

    [Fact]
    public void Equivalent_NeedsTwoExpressions()
    {
        Assert.Equal("Enter two expressions separated by a comma.", _calculator.Equivalent("A").Error);
    }

    [Fact]
    public void Simplify_RejectsBadInput()
    {
        Assert.Equal("Invalid expression", _calculator.Simplify("A AND").Error);
    }
}