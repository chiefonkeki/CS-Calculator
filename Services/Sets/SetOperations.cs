namespace CSculator.Services.Sets;

/// <summary>The set math itself. Each method returns a new set and never changes its inputs.</summary>
public static class SetOperations
{
    public static SetValue Union(SetValue a, SetValue b) =>
        new(a.Elements.Union(b.Elements));

    public static SetValue Intersection(SetValue a, SetValue b) =>
        new(a.Elements.Intersect(b.Elements));

    public static SetValue Difference(SetValue a, SetValue b) =>
        new(a.Elements.Except(b.Elements));

    public static SetValue SymmetricDifference(SetValue a, SetValue b) =>
        new(a.Elements.SymmetricExcept(b.Elements));

    /// <summary>True when every element of a is also in b. A set is a subset of itself.</summary>
    public static bool IsSubset(SetValue a, SetValue b) =>
        a.Elements.IsSubsetOf(b.Elements);

    public static string Format(SetValue value) => value.Format();
}
