using CSculator.Services;
using Xunit;

namespace CSculator.Tests;

public class BaseConverterTests
{
    [Fact]
    public void HexToDecimal()
    {
        var r = BaseConverter.Convert("1F", 16, 10);
        Assert.Equal("31", r.Value);
    }

    [Fact]
    public void DecimalToBinary_8Bit()
    {
        var r = BaseConverter.Convert("255", 10, 2, 8);
        Assert.Equal("11111111", r.Value);
    }

    [Fact]
    public void NegativeFive_TwosComplement()
    {
        var r = BaseConverter.Convert("-5", 10, 2, 8, signed: true);
        Assert.Equal("11111011", r.Value);
    }

    [Fact]
    public void InvalidBinaryDigit_IsRejected()
    {
        var r = BaseConverter.Convert("2", 2, 10);
        Assert.False(r.IsValid);
        Assert.Equal("Binary accepts only 0 and 1.", r.Error);
    }

    [Fact]
    public void Overflow_IsFlaggedAndTruncated()
    {
        var r = BaseConverter.Convert("300", 10, 2, 8);
        Assert.True(r.Overflow);
        Assert.Equal("00101100", r.Value);
    }
}