namespace CSculator.Services.Library;

/// <summary>
/// Trigonometric functions. Each one takes the angle mode, so sin(90) means 90 degrees
/// in degree mode and 90 radians in radian mode.
/// </summary>
public static class TrigOperations
{
    public static double Sin(double x, AngleMode mode) => Clean(Math.Sin(ToRadians(x, mode)));

    public static double Cos(double x, AngleMode mode) => Clean(Math.Cos(ToRadians(x, mode)));

    public static double Tan(double x, AngleMode mode) => Clean(Math.Tan(ToRadians(x, mode)));

    /// <summary>Inverse sine. The result is an angle in the current mode.</summary>
    public static double Asin(double x, AngleMode mode) => Clean(FromRadians(Math.Asin(x), mode));

    public static double Acos(double x, AngleMode mode) => Clean(FromRadians(Math.Acos(x), mode));

    public static double Atan(double x, AngleMode mode) => Clean(FromRadians(Math.Atan(x), mode));

    private static double ToRadians(double angle, AngleMode mode) =>
        mode == AngleMode.Degrees ? angle * Math.PI / 180 : angle;

    private static double FromRadians(double radians, AngleMode mode) =>
        mode == AngleMode.Degrees ? radians * 180 / Math.PI : radians;

    // Floating-point error makes sin(180°) come out as 1.2E-16 instead of 0.
    // Rounding to 12 decimal places hides that noise.
    private static double Clean(double value) => Math.Round(value, 12, MidpointRounding.AwayFromZero);
}