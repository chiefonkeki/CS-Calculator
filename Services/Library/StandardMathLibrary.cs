namespace CSculator.Services.Library;

public sealed class StandardMathLibrary : IMathLibrary
{
    // To add a constant or function, add one line here.
    private static readonly Dictionary<string, double> Constants = new()
    {
        ["e"] = Math.E,
        ["π"] = Math.PI,
    };

    private static readonly Dictionary<string, Func<double, double>> Functions = new()
    {
        ["abs"] = x => Math.Abs(x),
        ["√"] = x => Math.Sqrt(x),
    };

    public bool TryGetConstant(string name, out double value) =>
        Constants.TryGetValue(name, out value);

    public bool TryGetFunction(string name, out Func<double, double> function) =>
        Functions.TryGetValue(name, out function!);
}