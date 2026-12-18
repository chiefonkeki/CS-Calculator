using System.Globalization;

namespace CSculator.Services.NumTheory;

public static class NumTheoryOperations
{
    public static long Execute(string name, List<long> a, List<string>? steps = null)
    {
        switch (name)
        {
            case "gcd":    Require(a, 2, name); return Gcd(a[0], a[1], steps);
            case "lcm":    Require(a, 2, name); return Lcm(a[0], a[1], steps);
            case "mod":    Require(a, 2, name); return Mod(a[0], a[1], steps);
            case "modadd": Require(a, 3, name); return ModAdd(a[0], a[1], a[2], steps);
            case "modmul": Require(a, 3, name); return ModMul(a[0], a[1], a[2], steps);
            case "modpow": Require(a, 3, name); return ModPow(a[0], a[1], a[2], steps);
            case "modinv": Require(a, 2, name); return ModInverse(a[0], a[1], steps);
            default: throw new FormatException($"Unknown function '{name}'.");
        }
    }

    private static void Require(List<long> args, int count, string name)
    {
        if (args.Count != count)
            throw new FormatException($"{name} needs {count} arguments.");
    }

    public static long Gcd(long a, long b, List<string>? steps = null)
    {
        a = Math.Abs(a);
        b = Math.Abs(b);
        while (b != 0)
        {
            var r = a % b;
            steps?.Add($"{a} = {a / b} × {b} + {r}");
            (a, b) = (b, r);
        }
        steps?.Add($"GCD = {a}");
        return a;
    }

    public static long Lcm(long a, long b, List<string>? steps = null)
    {
        if (a == 0 || b == 0)
        {
            steps?.Add("One input is 0 → LCM = 0");
            return 0;
        }
        var g = Gcd(a, b, steps);
        var result = Math.Abs(a / g * b);
        steps?.Add($"LCM = |{a} / {g} × {b}| = {result}");
        return result;
    }

    public static long Mod(long a, long m, List<string>? steps = null)
    {
        if (m <= 0) throw new ArgumentException("Modulus must be positive.");
        var result = ((a % m) + m) % m;
        steps?.Add($"{a} mod {m} = {result}");
        return result;
    }

    public static long ModAdd(long a, long b, long m, List<string>? steps = null)
    {
        var am = Mod(a, m);
        var bm = Mod(b, m);
        var result = Mod(am + bm, m);
        steps?.Add($"({a} mod {m} + {b} mod {m}) mod {m} = ({am} + {bm}) mod {m} = {result}");
        return result;
    }

    public static long ModMul(long a, long b, long m, List<string>? steps = null)
    {
        var am = Mod(a, m);
        var bm = Mod(b, m);
        var result = Mod(am * bm, m);
        steps?.Add($"({a} mod {m} × {b} mod {m}) mod {m} = ({am} × {bm}) mod {m} = {result}");
        return result;
    }

    public static long ModPow(long a, long exp, long m, List<string>? steps = null)
    {
        if (exp < 0) throw new ArgumentException("Exponent must be non-negative.");
        long result = 1 % m;
        a = Mod(a, m);
        steps?.Add($"Start: base = {a}, exp = {exp}, mod = {m}");
        while (exp > 0)
        {
            if ((exp & 1) == 1)
            {
                result = ModMul(result, a, m);
                steps?.Add($"Odd exp ({exp}): result = {result}");
            }
            a = ModMul(a, a, m);
            exp >>= 1;
            if (exp > 0)
                steps?.Add($"Square base → {a}, exp = {exp}");
        }
        steps?.Add($"Result = {result}");
        return result;
    }

    public static long ModInverse(long a, long m, List<string>? steps = null)
    {
        long oldR = Mod(a, m), rr = m;
        long oldS = 1, ss = 0;

        while (rr != 0)
        {
            long q = oldR / rr;
            steps?.Add($"{oldR} = {q} × {rr} + {oldR - q * rr}");
            (oldR, rr) = (rr, oldR - q * rr);
            (oldS, ss) = (ss, oldS - q * ss);
        }

        if (oldR != 1)
            throw new ArgumentException("Inverse does not exist (a and m are not coprime).");
        var result = Mod(oldS, m);
        steps?.Add($"Inverse = {oldS} mod {m} = {result}");
        return result;
    }
}