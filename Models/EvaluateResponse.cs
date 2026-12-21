namespace CSculator.Models;

/// <summary>Typed JSON payload returned by <see cref="Controllers.CalculatorController.Evaluate"/>.</summary>
public sealed record EvaluateResponse(
    string Result,
    object? Bases = null,
    object? Table = null,
    IReadOnlyList<string>? Steps = null,
    string? Error = null,
    object? Circuit = null);
