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
    [InlineData("8", "oct", "'8' is not a valid digit in base 8.")]
    [InlineData("A", "dec", "'A' is not a valid digit in base 10.")]
    [InlineData("0b102", "base", "'2' is not a valid digit in base 2.")]
    [InlineData("0o18", "base", "'8' is not a valid digit in base 8.")]
    [InlineData("0x1G", "base", "'G' is not a valid digit in base 16.")]
    [InlineData("5 / 0", "dec", "Cannot divide by zero")]
    public void Invalid_input_returns_a_message(string expression, string mode, string expected)
    {
        var result = _calculator.Evaluate(expression, mode);

        Assert.Equal(expected, result.Result);
        Assert.Null(result.Bases);
    }

    [Theory]
    [InlineData("0b1010 + 5", "15")]
    [InlineData("0xFF * 0b10", "510")]
    [InlineData("0o17 + 0b1", "16")]
    [InlineData("0x10 - 0o10", "8")]
    public void Unified_base_mode_supports_cross_base_operations(string expression, string expected)
    {
        IProgrammerCalculator iface = _calculator;
        var result = iface.Evaluate(expression, "base");

        Assert.Equal(expected, result.Result);
        Assert.NotNull(result.Bases);
        Assert.NotNull(result.Steps);
        Assert.Contains(result.Steps!, s => s.Contains("Decimal:"));
    }

    [Theory]
    [InlineData("127 + 1", 8, true, "-128")]
    [InlineData("255 + 1", 8, false, "0")]
    [InlineData("-5", 8, false, "251")]
    [InlineData("7 + 2", 4, true, "-7")]
    [InlineData("15 + 1", 4, false, "0")]
    [InlineData("0xFF + 1", 8, false, "0")]
    public void Bit_length_and_signedness_wrap_consistently(string expression, int bits, bool signed, string expected)
    {
        IProgrammerCalculator iface = _calculator;
        var result = iface.Evaluate(expression, "base", bits, signed);

        Assert.Equal(expected, result.Result);
    }

    [Theory]
    [InlineData("256", 8, false)]
    [InlineData("1 << 8", 8, true)]
    [InlineData("1 << -1", 8, true)]
    public void Out_of_range_values_and_shifts_return_clear_error(string expression, int bits, bool signed)
    {
        IProgrammerCalculator iface = _calculator;
        var result = iface.Evaluate(expression, "base", bits, signed);

        Assert.Null(result.Bases);
        Assert.False(string.IsNullOrWhiteSpace(result.Result));
    }
}