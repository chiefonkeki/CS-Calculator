using CSculator.Services.Programmer;
using Xunit;

namespace CSculator.Tests;

public class ProgrammerCalculatorTests
{
    private readonly ProgrammerCalculator _calculator = new();

    [Theory]
    [InlineData("FF + 1", "hex", "100")]
    [InlineData("1010 + 0x0A", "bin", "10100")]
    [InlineData("0xFF + 0b101", "dec", "260")]
    [InlineData("1 << 100", "bin", "10000")]
    [InlineData("777 / 7", "oct", "111")]
    [InlineData("~0", "bin", "-1")]
    public void Results_are_shown_in_the_selected_base(string expression, string mode, string expected)
    {
        Assert.Equal(expected, _calculator.Evaluate(expression, mode).Result);
    }

    [Theory]
    [InlineData("12 AND 10", "dec", "8")]
    [InlineData("12 OR 10", "dec", "14")]
    [InlineData("12 XOR 10", "dec", "6")]
    [InlineData("NOT 0", "dec", "-1")]
    [InlineData("17 MOD 5", "dec", "2")]
    [InlineData("TWOS(5)", "dec", "-5")]
    [InlineData("1100 AND 1010", "bin", "1000")]
    [InlineData("1AND1", "bin", "1")]
    public void Word_operators_are_evaluated(string expression, string mode, string expected)
    {
        Assert.Equal(expected, _calculator.Evaluate(expression, mode).Result);
    }

    [Fact]
    public void Every_base_is_reported()
    {
        var result = _calculator.Evaluate("0xFF", "dec");

        Assert.NotNull(result.Bases);
        Assert.Equal("255", result.Bases["dec"]);
        Assert.Equal("11111111", result.Bases["bin"]);
        Assert.Equal("377", result.Bases["oct"]);
        Assert.Equal("FF", result.Bases["hex"]);
    }

    [Theory]
    [InlineData("G", "hex", "'G' is not a valid digit in base 16.")]
    [InlineData("2", "bin", "'2' is not a valid digit in base 2.")]
    [InlineData("5 / 0", "dec", "Cannot divide by zero")]
    public void Invalid_input_returns_a_message(string expression, string mode, string expected)
    {
        var result = _calculator.Evaluate(expression, mode);

        Assert.Equal(expected, result.Result);
        Assert.Null(result.Bases);
    }
}