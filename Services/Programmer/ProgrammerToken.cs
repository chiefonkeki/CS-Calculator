using System.Numerics;

namespace CSculator.Services.Programmer;

public enum ProgrammerTokenKind
{
    Number,
    Operator,
    LeftParen,
    RightParen,
    End
}

/// <summary>
/// A piece of programmer input. Numbers carry their value in Value.
/// Operators and words carry their text, such as "+" or "AND".
/// </summary>
public sealed record ProgrammerToken(ProgrammerTokenKind Kind, string Text = "", BigInteger Value = default);
