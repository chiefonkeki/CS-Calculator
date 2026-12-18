using CSculator.Services.Logic;
using Xunit;

namespace CSculator.Tests;

public class LogicCalculatorTests
{
    [Theory]
    [InlineData("0 AND 0", "0")]
    [InlineData("1 AND 1", "1")]
    [InlineData("1 AND 0", "0")]
    [InlineData("0 OR 1", "1")]
    [InlineData("NOT 0", "1")]
    [InlineData("NOT NOT 1", "1")]
    [InlineData("1 XOR 1", "0")]
    [InlineData("1 XNOR 1", "1")]
    [InlineData("1 NAND 1", "0")]
    [InlineData("0 NOR 0", "1")]
    [InlineData("1 → 0", "0")]
    [InlineData("0 → 0", "1")]
    [InlineData("1 ↔ 1", "1")]
    [InlineData("1 ↔ 0", "0")]
    [InlineData("1 AND NOT 0", "1")]
    [InlineData("1 OR 1 AND 0", "1")]
    [InlineData("(1 OR 1) AND 0", "0")]
    [InlineData("0 → 1 → 0", "1")]
    [InlineData("2 AND 1", "Logic Gates accepts only 0 and 1.")]
    [InlineData("10", "Invalid expression")]
    [InlineData("1 AND", "Invalid expression")]
    [InlineData("1 + 1", "Invalid expression")]
    [InlineData("(1 OR 0", "Missing ')'.")]
    public void Evaluate_GivesExpectedResult(string input, string expected)
    {
        Assert.Equal(expected, new LogicCalculator().Evaluate(input));
    }
}