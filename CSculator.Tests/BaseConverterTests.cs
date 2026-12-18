using CSculator.Services.Library;
using Xunit;

namespace CSculator.Tests;

public class BaseConverterTests
{
    [Fact]
    public void HexToDecimal() =>
        Assert.Equal(31L, BaseConverter.FromBase("1F", 16));

    [Fact]
    public void LowercaseLetters_AreAccepted() =>
        Assert.Equal(255L, BaseConverter.FromBase("ff", 16));

    [Fact]
    public void DecimalToBinary() =>
        Assert.Equal("11111111", BaseConverter.ToBase(255, 2));

    [Fact]
    public void Zero_IsWrittenAsZero() =>
        Assert.Equal("0", BaseConverter.ToBase(0, 16));

    [Fact]
    public void NegativeValues_GetMinusSign() =>
        Assert.Equal("-101", BaseConverter.ToBase(-5, 2));

    [Fact]
    public void LongMinValue_DoesNotOverflow() =>
        Assert.Equal("-8000000000000000", BaseConverter.ToBase(long.MinValue, 16));

    [Fact]
    public void InvalidDigit_IsRejected()
    {
        var ex = Assert.Throws<FormatException>(() => BaseConverter.FromBase("2", 2));
        Assert.Equal("'2' is not a valid digit in base 2.", ex.Message);
    }

    [Fact]
    public void ValueTooBigForLong_ThrowsOverflow() =>
        Assert.Throws<OverflowException>(() => BaseConverter.FromBase("FFFFFFFFFFFFFFFFF", 16));

    [Fact]
    public void BadRadix_IsRejected() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => BaseConverter.ToBase(5, 1));
}