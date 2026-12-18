namespace CSculator.Services.Library;

/// <summary>Defines the named constants and functions the calculator knows.</summary>
public interface IMathLibrary
{
    bool TryGetConstant(string name, out double value);

    bool TryGetFunction(string name, out Func<double, double> function);

    /// <summary>Functions whose result depends on the angle mode, such as sin and asin.</summary>
    bool TryGetAngleFunction(string name, AngleMode angle, out Func<double, double> function);

    bool TryGetBinaryFunction(string name, out Func<double, double, double> function);
}