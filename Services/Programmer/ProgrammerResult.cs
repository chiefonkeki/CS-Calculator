namespace CSculator.Services.Programmer;

/// <summary>The text to show, the value in every base, and the evaluation steps. Bases is null when the input was invalid.</summary>
public sealed record ProgrammerResult(
    string Result,
    IReadOnlyDictionary<string, string>? Bases,
    IReadOnlyList<string>? Steps = null);