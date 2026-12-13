using CSculator.Services;
using Xunit;

namespace CSculator.Tests;

public class ProgrammerModeTests
{
    [Fact]
    public void And_Binary_MatchesFsd()
    {
        var r = ProgrammerMode.Evaluate("1100 AND 1010", "bin");
        Assert.Equal("1000", r.Result);
        Assert.Equal("8", r.Bases!["dec"]);
        Assert.Equal("8", r.Bases["hex"]);
    }

    [Fact]
    public void Or_Hex() =>
        Assert.Equal("FF", ProgrammerMode.Evaluate("F0 OR 0F", "hex").Result);

    [Fact]
    public void Xor_Decimal() =>
        Assert.Equal("6", ProgrammerMode.Evaluate("5 XOR 3", "dec").Result);

    [Fact]
    public void Not_Zero_IsAllOnes()
    {
        var r = ProgrammerMode.Evaluate("NOT 0", "dec");
        Assert.Equal("-1", r.Result);
        Assert.Equal("FFFFFFFF", r.Bases!["hex"]);
    }

    [Fact]
    public void Shifts()
    {
        Assert.Equal("16", ProgrammerMode.Evaluate("1 << 4", "dec").Result);
        Assert.Equal("4", ProgrammerMode.Evaluate("16 >> 2", "dec").Result);
    }

    [Fact]
    public void Mod() =>
        Assert.Equal("2", ProgrammerMode.Evaluate("17 mod 5", "dec").Result);

    [Fact]
    public void Precedence_MultiplyBeforeAdd() =>
        Assert.Equal("14", ProgrammerMode.Evaluate("2 + 3 × 4", "dec").Result);

    [Fact]
    public void Twos_Complement() =>
        Assert.Equal("-5", ProgrammerMode.Evaluate("twos(5)", "dec").Result);

    [Fact]
    public void DivideByZero() =>
        Assert.Equal("Cannot divide by zero", ProgrammerMode.Evaluate("5 ÷ 0", "dec").Result);

    [Fact]
    public void UnicodeMinus_Works() =>
        Assert.Equal("FFFFFFFB", ProgrammerMode.Evaluate("−5", "dec").Bases!["hex"]);
}