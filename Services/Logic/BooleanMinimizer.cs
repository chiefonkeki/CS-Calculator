namespace CSculator.Services.Logic;

/// <summary>
/// Finds a shortest sum of products for up to 4 variables. A term is (Mask, Value):
/// Mask marks the variables it uses, Value says which of those must be 1.
/// </summary>
public static class BooleanMinimizer
{
    public static string Minimize(IReadOnlyList<string> names, bool[] outputs)
    {
        var minterms = Enumerable.Range(0, outputs.Length).Where(row => outputs[row]).ToList();

        if (minterms.Count == 0)
        {
            return "0";
        }

        if (minterms.Count == outputs.Length)
        {
            return "1";
        }

        var primes = PrimeImplicants(outputs);
        List<(int Mask, int Value)>? best = null;
        Search(minterms, []);

        return SumOfProducts(names, best!);

        // Tries every prime that covers the first uncovered minterm.
        void Search(List<int> uncovered, List<(int Mask, int Value)> chosen)
        {
            if (uncovered.Count == 0)
            {
                if (best is null || IsShorter(chosen, best))
                {
                    best = [.. chosen];
                }

                return;
            }

            if (best is not null && chosen.Count >= best.Count)
            {
                return;
            }

            foreach (var prime in primes.Where(p => Covers(p, uncovered[0])))
            {
                chosen.Add(prime);
                Search(uncovered.Where(row => !Covers(prime, row)).ToList(), chosen);
                chosen.RemoveAt(chosen.Count - 1);
            }
        }
    }

    public static string SumOfProducts(IReadOnlyList<string> names, List<(int Mask, int Value)> terms)
    {
        var products = terms
            .OrderByDescending(t => t.Mask)
            .ThenBy(t => t.Value)
            .Select(t => Literals(names, t.Mask, t.Value))
            .ToList();

        return Join(products, " AND ", " OR ");
    }

    public static string ProductOfSums(IReadOnlyList<string> names, List<int> maxterms)
    {
        var allBits = (1 << names.Count) - 1;

        // A maxterm clause uses the opposite of each bit.
        var sums = maxterms.Select(row => Literals(names, allBits, ~row)).ToList();

        return sums.Count == 1 && sums[0].Count == 0 ? "0" : Join(sums, " OR ", " AND ");
    }

    private static List<(int Mask, int Value)> PrimeImplicants(bool[] outputs)
    {
        var size = outputs.Length;
        var implicants = new List<(int Mask, int Value)>();

        for (var mask = 0; mask < size; mask++)
        {
            for (var value = 0; value < size; value++)
            {
                var term = (Mask: mask, Value: value);

                if ((value & ~mask) == 0
                    && Enumerable.Range(0, size).All(row => !Covers(term, row) || outputs[row]))
                {
                    implicants.Add(term);
                }
            }
        }

        // Prime: no other implicant uses a subset of its literals.
        return implicants
            .Where(t => !implicants.Any(o =>
                o != t && (o.Mask & t.Mask) == o.Mask && (t.Value & o.Mask) == o.Value))
            .ToList();
    }

    private static bool Covers((int Mask, int Value) term, int row) => (row & term.Mask) == term.Value;

    // Fewer terms first, then fewer literals.
    private static bool IsShorter(List<(int Mask, int Value)> a, List<(int Mask, int Value)> b) =>
        a.Count < b.Count || (a.Count == b.Count && LiteralCount(a) < LiteralCount(b));

    private static int LiteralCount(List<(int Mask, int Value)> terms) =>
        terms.Sum(t => System.Numerics.BitOperations.PopCount((uint)t.Mask));

    private static List<string> Literals(IReadOnlyList<string> names, int mask, int value)
    {
        var literals = new List<string>();

        for (var i = 0; i < names.Count; i++)
        {
            var bit = 1 << (names.Count - 1 - i);

            if ((mask & bit) != 0)
            {
                literals.Add((value & bit) != 0 ? names[i] : $"NOT {names[i]}");
            }
        }

        return literals;
    }

    private static string Join(List<List<string>> groups, string inner, string outer) =>
        string.Join(outer, groups.Select(group =>
        {
            if (group.Count == 0)
            {
                return "1";
            }

            var text = string.Join(inner, group);
            return groups.Count > 1 && group.Count > 1 ? $"({text})" : text;
        }));
}