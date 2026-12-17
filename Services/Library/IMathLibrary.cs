namespace CSculator.Services.Library;

/// <summary>Defines the named constants and functions the calculator knows.</summary>
public interface IMathLibrary
{
    bool TryGetConstant(string name, out double value);

    bool TryGetFunction(string name, out Func<double, double> function);
}