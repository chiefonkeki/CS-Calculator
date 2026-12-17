using CSculator.Services.Parsing;
using Xunit;

namespace CSculator.Tests;

public class TokenizerTests
{
    private readonly Tokenizer _tokenizer = new();

    [Fact]
    public void Splits_expression_into_expected_tokens()
    {
        var tokens = _tokenizer.Tokenize("2+3");

        Assert.Equal(TokenKind.Number, tokens[0].Kind);
        Assert.Equal(2, tokens[0].Value);
        Assert.Equal(TokenKind.Operator, tokens[1].Kind);
        Assert.Equal("+", tokens[1].Text);
        Assert.Equal(TokenKind.Number, tokens[2].Kind);
        Assert.Equal(TokenKind.End, tokens[^1].Kind);
    }

    [Fact]
    public void Unicode_operators_map_to_ascii_text()
    {
        var tokens = _tokenizer.Tokenize("3×4");
        Assert.Equal("*", tokens[1].Text);
    }

    [Fact]
    public void Unknown_character_throws_format_exception()
    {
        Assert.Throws<FormatException>(() => _tokenizer.Tokenize("2 $ 3"));
    }
}