namespace CSculator.Services.Sets;

/// <summary>Stores named sets, such as A = {1, 2, 3}, so later expressions can use them.</summary>
public sealed class SetMemory
{
    private readonly Dictionary<string, SetValue> _sets = new();

    public void Store(string name, SetValue value) => _sets[name] = value;

    public bool TryGet(string name, out SetValue value) =>
        _sets.TryGetValue(name, out value!);
}
