using CSculator.Services.Library;
using Xunit;

namespace CSculator.Tests;

public class StandardMathLibraryTests
{
    private readonly StandardMathLibrary _library = new();

    [Fact]
    public void Known_function_is_found()
    {
        Assert.True(_library.TryGetFunction("abs", out var abs));
        Assert.Equal(5, abs(-5));
    }

    [Fact]
    public void Unknown_function_is_not_found()
    {
        Assert.False(_library.TryGetFunction("sin", out _));
    }

    [Fact]
    public void Known_constant_is_found()
    {
        Assert.True(_library.TryGetConstant("π", out var pi));
        Assert.Equal(Math.PI, pi);
    }
}