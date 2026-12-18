namespace CSculator.Services.Programmer;

/// <summary>The text to show, plus the value in every base. Bases is null when the input was invalid.</summary>
public sealed record ProgrammerResult(string Result, IReadOnlyDictionary<string, string>? Bases);