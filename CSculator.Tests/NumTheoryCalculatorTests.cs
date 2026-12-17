using CSculator.Services;
using CSculator.Services.NumTheory;
using Xunit;

namespace CSculator.Tests;

public class NumTheoryCalculatorTests
{
    private readonly NumTheoryCalculator _calc = new();

    [Theory]
    [InlineData("gcd(48, 18)", "6")]
    [InlineData("gcd(0, 5)", "5")]
    [InlineData("gcd(-12, 18)", "6")]
    [InlineData("gcd(7, 13)", "1")]
    [InlineData("GCD(48, 18)", "6")]
    [InlineData("  gcd( 48 ,18 )  ", "6")]
    public void Gcd_ReturnsExpected(string expr, string expected) =>
        Assert.Equal(expected, _calc.Evaluate(expr));

    [Theory]
    [InlineData("lcm(4, 6)", "12")]
    [InlineData("lcm(0, 5)", "0")]
    [InlineData("lcm(-4, 6)", "12")]
    [InlineData("lcm(7, 13)", "91")]
    public void Lcm_ReturnsExpected(string expr, string expected) =>
        Assert.Equal(expected, _calc.Evaluate(expr));

    [Theory]
    [InlineData("17 mod 5", "2")]
    [InlineData("-3 mod 5", "2")]
    [InlineData("mod(17, 5)", "2")]
    [InlineData("mod(-3, 5)", "2")]
    [InlineData("10 mod 1", "0")]
    [InlineData("0 mod 7", "0")]
    public void Mod_ReturnsExpected(string expr, string expected) =>
        Assert.Equal(expected, _calc.Evaluate(expr));

    [Theory]
    [InlineData("modadd(7, 8, 5)", "0")]
    [InlineData("modadd(-1, 0, 5)", "4")]
    [InlineData("modmul(7, 8, 5)", "1")]
    [InlineData("modmul(-3, 4, 5)", "3")]
    public void ModAddAndMul_ReturnExpected(string expr, string expected) =>
        Assert.Equal(expected, _calc.Evaluate(expr));

    [Theory]
    [InlineData("modpow(2, 10, 1000)", "24")]
    [InlineData("modpow(3, 4, 7)", "4")]
    [InlineData("modpow(5, 0, 7)", "1")]
    [InlineData("modpow(5, 3, 1)", "0")]
    public void ModPow_ReturnsExpected(string expr, string expected) =>
        Assert.Equal(expected, _calc.Evaluate(expr));

    [Theory]
    [InlineData("modinv(3, 11)", "4")]
    [InlineData("modinv(10, 17)", "12")]
    [InlineData("modinv(-3, 11)", "7")]
    public void ModInverse_ReturnsExpected(string expr, string expected) =>
        Assert.Equal(expected, _calc.Evaluate(expr));

    [Theory]
    [InlineData("5 mod 0", "Modulus must be positive.")]
    [InlineData("5 mod -3", "Modulus must be positive.")]
    [InlineData("modpow(2, -1, 5)", "Exponent must be non-negative.")]
    [InlineData("modinv(2, 4)", "Inverse does not exist (a and m are not coprime).")]
    public void MathErrors_ReturnMessage(string expr, string expected) =>
        Assert.Equal(expected, _calc.Evaluate(expr));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("-")]
    [InlineData("5 $ 3")]
    [InlineData("foo(1, 2)")]
    [InlineData("gcd(1)")]
    [InlineData("gcd(1, 2, 3)")]
    [InlineData("gcd(1,)")]
    [InlineData("gcd(1 2)")]
    [InlineData("gcd(a, 2)")]
    [InlineData("gcd 48, 18")]
    [InlineData("gcd(48, 18")]
    public void InvalidSyntax_ReturnsInvalidExpressionMessage(string expr) =>
        Assert.Equal(Calculator.InvalidExpressionMessage, _calc.Evaluate(expr));
}