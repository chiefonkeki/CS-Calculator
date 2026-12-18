namespace CSculator.Services.Programmer;

public interface IProgrammerCalculator
{
    /// <summary>
    /// mode is one of "dec", "bin", "oct", or "hex". It sets the base for literals
    /// without a prefix and the base of Result.
    /// </summary>
    ProgrammerResult Evaluate(string expression, string mode);
}