namespace CSculator.Services.Sets;

/// <summary>Stores named sets, such as A = {1, 2, 3}, so later expressions can use them.</summary>
public sealed class SetMemory
{
    private readonly Dictionary<string, SortedSet<double>> _sets = new();

    public void Store(string name, SortedSet<double> value) => _sets[name] = value;

    public bool TryGet(string name, out SortedSet<double> value) =>
        _sets.TryGetValue(name, out value!);
}