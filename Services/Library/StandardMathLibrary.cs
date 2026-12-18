namespace CSculator.Services.Library;

public sealed class StandardMathLibrary : IMathLibrary
{
    private static readonly Dictionary<string, double> Constants = new()
    {
        ["e"] = Math.E,
        ["π"] = Math.PI,
    };

    private static readonly Dictionary<string, Func<double, double>> Functions = new()
    {
        ["abs"] = x => Math.Abs(x),
        ["√"] = x => Math.Sqrt(x),
        ["log"] = x => Math.Log10(x),   // base 10
        ["ln"] = x => Math.Log(x),      // natural log, base e
    };

    private static readonly Dictionary<string, Func<double, AngleMode, double>> AngleFunctions = new()
    {
        ["sin"] = TrigOperations.Sin,
        ["cos"] = TrigOperations.Cos,
        ["tan"] = TrigOperations.Tan,
        ["asin"] = TrigOperations.Asin,
        ["acos"] = TrigOperations.Acos,
        ["atan"] = TrigOperations.Atan,
    };

    private static readonly Dictionary<string, Func<double, double, double>> BinaryFunctions = new()
    {
        ["mod"] = BinaryOperations.Mod,
        ["GCD"] = BinaryOperations.Gcd,
        ["LCM"] = BinaryOperations.Lcm,
        ["nCr"] = BinaryOperations.Combinations,
        ["logb"] = BinaryOperations.LogBase,   
    };

    public bool TryGetConstant(string name, out double value) =>
        Constants.TryGetValue(name, out value);

    public bool TryGetFunction(string name, out Func<double, double> function) =>
        Functions.TryGetValue(name, out function!);

    public bool TryGetAngleFunction(string name, AngleMode angle, out Func<double, double> function)
    {
        if (AngleFunctions.TryGetValue(name, out var fn))
        {
            // Bind the current angle mode, so the parser calls it like any one-argument function.
            function = x => fn(x, angle);
            return true;
        }

        function = _ => 0;
        return false;
    }

    public bool TryGetBinaryFunction(string name, out Func<double, double, double> function) =>
        BinaryFunctions.TryGetValue(name, out function!);
}