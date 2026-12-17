namespace CSculator.Services.Parsing;

public enum TokenKind
{
    Number,
    Operator,
    Name,
    LeftParen,
    RightParen,
    LeftBrace,
    RightBrace,
    Comma,
    End
}

public sealed record Token(TokenKind Kind, string Text = "", double Value = 0);