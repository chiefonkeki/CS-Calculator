using CSculator.Services.Discrete;
using Xunit;

namespace CSculator.Tests;

public class DiscreteCalculatorTests
{
    [Theory]
    [InlineData("5!", "120")]
    [InlineData("(1+2)!", "6")]
    [InlineData("20!", "2432902008176640000")]
    [InlineData("nPr(5, 2)", "20")]
    [InlineData("nCr(5, 2)", "10")]
    [InlineData("nCr(10, 0)", "1")]
    [InlineData("gcd(48, 18)", "6")]
    [InlineData("gcd(12, 18, 24)", "6")]
    [InlineData("lcm(48, 18)", "144")]
    [InlineData("17 mod 5", "2")]
    [InlineData("−7 mod 5", "3")]
    [InlineData("fib(10)", "55")]
    [InlineData("2 + 3 × 4", "14")]
    [InlineData("7 ÷ 2", "3.5")]
    [InlineData("6 ÷ 2", "3")]
    [InlineData("2^10", "1024")]
    [InlineData("2^3^2", "512")]
    [InlineData("−2^2", "-4")]
    [InlineData("abs(−5)", "5")]
    [InlineData("2.5 + 1", "3.5")]
    [InlineData("0.1 + 0.2", "0.3")]
    [InlineData("7.5 ÷ 2", "3.75")]
    [InlineData("floor(2.7)", "2")]
    [InlineData("floor(−2.5)", "-3")]
    [InlineData("ceil(2.1)", "3")]
    [InlineData("log2(8)", "3")]
    [InlineData("√(25)", "5")]
    [InlineData("√(2)", "1.4142135623731")]
    [InlineData("5E3", "5000")]
    [InlineData("2E−3", "0.002")]
    [InlineData("2^(−1)", "0.5")]
    [InlineData("floor(log2(10))!", "6")]
    public void Evaluate_GivesResult(string input, string expected)
    {
        Assert.Equal(expected, new DiscreteCalculator().Evaluate(input));
    }

    [Theory]
    [InlineData("5 ÷ 0", "Cannot divide by zero")]
    [InlineData("5 mod 0", "Cannot divide by zero")]
    [InlineData("nCr(2, 5)", "r cannot be greater than n.")]
    [InlineData("(−3)!", "Factorial needs a non-negative whole number.")]
    [InlineData("2.5!", "Factorial needs a whole number.")]
    [InlineData("√(−1)", "√ needs a non-negative number.")]
    [InlineData("log2(0)", "log₂ needs a positive number.")]
    [InlineData("2 +", "Invalid expression")]
    [InlineData("foo(3)", "Invalid expression")]
    [InlineData("1.2.3", "Invalid expression")]
    public void Evaluate_RejectsBadInput(string input, string expected)
    {
        Assert.Equal(expected, new DiscreteCalculator().Evaluate(input));
    }
}