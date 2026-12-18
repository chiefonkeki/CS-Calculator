using CSculator.Services.Logic;
using Xunit;

namespace CSculator.Tests;

public class TruthTableCalculatorTests
{
    private readonly TruthTableCalculator _calculator = new();

    [Theory]
    [InlineData("A AND B", "0001")]
    [InlineData("A OR B", "0111")]
    [InlineData("A → B", "1101")]
    [InlineData("B → A", "1011")]
    [InlineData("NOT A", "10")]
    [InlineData("A OR NOT A", "11")]
    [InlineData("1 AND 0", "0")]
    public void Build_GivesResultColumn(string input, string expected)
    {
        var table = _calculator.Build(input).Table!;

        Assert.Equal(expected, string.Concat(table.Rows.Select(row => row[^1])));
    }

    [Fact]
    public void Build_WithFourVariables_GivesSixteenRows()
    {
        var table = _calculator.Build("D AND C AND B AND A").Table!;

        Assert.Equal(["A", "B", "C", "D", "Result"], table.Headers);
        Assert.Equal(16, table.Rows.Count);
    }

    [Theory]
    [InlineData("A AND")]
    [InlineData("AB")]
    [InlineData("E OR A")]
    [InlineData("A + B")]
    public void Build_RejectsBadInput(string input)
    {
        var outcome = _calculator.Build(input);

        Assert.Null(outcome.Table);
        Assert.Equal("Invalid expression", outcome.Error);
    }
}