using System.Globalization;

namespace CSculator.Services.Sets;

/// <summary>The set math itself. Each method returns a new set and never changes its inputs.</summary>
public static class SetOperations
{
    public static SortedSet<double> Union(SortedSet<double> a, SortedSet<double> b)
    {
        var result = new SortedSet<double>(a);
        result.UnionWith(b);
        return result;
    }

    public static SortedSet<double> Intersection(SortedSet<double> a, SortedSet<double> b)
    {
        var result = new SortedSet<double>(a);
        result.IntersectWith(b);
        return result;
    }

    public static SortedSet<double> Difference(SortedSet<double> a, SortedSet<double> b)
    {
        var result = new SortedSet<double>(a);
        result.ExceptWith(b);
        return result;
    }

    /// <summary>True when every element of a is also in b. A set is a subset of itself.</summary>
    public static bool IsSubset(SortedSet<double> a, SortedSet<double> b) => a.IsSubsetOf(b);

    public static string Format(IEnumerable<double> items)
    {
        var text = items.Select(x => x.ToString(CultureInfo.InvariantCulture)).ToList();
        return text.Count == 0 ? "∅" : "{" + string.Join(", ", text) + "}";
    }
}