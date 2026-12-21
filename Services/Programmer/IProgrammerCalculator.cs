using CSculator.Services;

namespace CSculator.Services.Programmer;

public interface IProgrammerCalculator
{
    /// <summary>
    /// Evaluates an integer expression. <paramref name="mode"/> is "base" (default, decimal
    /// unless prefixed with 0b/0o/0x) or one of "dec", "bin", "oct", "hex".
    /// </summary>
    ProgrammerResult Evaluate(
        string expression,
        string mode = CalculatorModes.Base,
        int bits = 64,
        bool signed = true);
}
