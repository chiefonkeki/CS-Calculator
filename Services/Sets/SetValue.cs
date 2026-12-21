using System.Collections.Immutable;
using System.Globalization;

namespace CSculator.Services.Sets;

/// <summary>An element inside a <see cref="SetValue"/>: either a number or a nested set.</summary>
public abstract record SetElement : IComparable<SetElement>
{
    public int CompareTo(SetElement? other)
    {
        if (other is null) return 1;

        return (this, other) switch
        {
            (NumberElement a, NumberElement b) => a.Value.CompareTo(b.Value),
            (NumberElement, SetElementSet) => -1,
            (SetElementSet, NumberElement) => 1,
            (SetElementSet a, SetElementSet b) => a.Value.CompareTo(b.Value),
            _ => 0
        };
    }

    public abstract string Format();
}

public sealed record NumberElement(double Value) : SetElement
{
    public override string Format() => Value.ToString(CultureInfo.InvariantCulture);
}

public sealed record SetElementSet(SetValue Value) : SetElement
{
    public override string Format() => Value.FormatAsElement();
}

/// <summary>Immutable, sorted, deduplicated mathematical set supporting nested sets.</summary>
public sealed class SetValue : IEquatable<SetValue>, IComparable<SetValue>
{
    public static readonly SetValue Empty = new(ImmutableSortedSet<SetElement>.Empty);

    public ImmutableSortedSet<SetElement> Elements { get; }

    public SetValue(IEnumerable<SetElement> elements)
    {
        Elements = elements is ImmutableSortedSet<SetElement> sorted
            ? sorted
            : ImmutableSortedSet.CreateRange(elements);
    }

    public string Format() =>
        Elements.Count == 0
            ? "∅"
            : "{" + string.Join(",", Elements.Select(e => e.Format())) + "}";

    public string FormatAsElement() =>
        Elements.Count == 0 ? "{}" : Format();

    public bool Equals(SetValue? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        return Elements.Count == other.Elements.Count && Elements.SequenceEqual(other.Elements);
    }

    public override bool Equals(object? obj) => obj is SetValue other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var element in Elements)
        {
            hash.Add(element);
        }
        return hash.ToHashCode();
    }

    public int CompareTo(SetValue? other)
    {
        if (other is null) return 1;
        var countCmp = Elements.Count.CompareTo(other.Elements.Count);
        if (countCmp != 0) return countCmp;

        using var left = Elements.GetEnumerator();
        using var right = other.Elements.GetEnumerator();

        while (true)
        {
            var hasLeft = left.MoveNext();
            var hasRight = right.MoveNext();
            if (!hasLeft && !hasRight) return 0;
            if (!hasLeft) return -1;
            if (!hasRight) return 1;

            var cmp = left.Current.CompareTo(right.Current);
            if (cmp != 0) return cmp;
        }
    }
}
