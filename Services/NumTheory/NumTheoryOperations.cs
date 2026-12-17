using System.Globalization;

namespace CSculator.Services.NumTheory;


public static class NumTheoryOperations
{
    public static long Execute(string name, List<long> a)
    {
        switch (name)
        {
            case "gcd":    Require(a, 2, name); return Gcd(a[0], a[1]);
            case "lcm":    Require(a, 2, name); return Lcm(a[0], a[1]);
            case "mod":    Require(a, 2, name); return Mod(a[0], a[1]);
            case "modadd": Require(a, 3, name); return ModAdd(a[0], a[1], a[2]);
            case "modmul": Require(a, 3, name); return ModMul(a[0], a[1], a[2]);
            case "modpow": Require(a, 3, name); return ModPow(a[0], a[1], a[2]);
            case "modinv": Require(a, 2, name); return ModInverse(a[0], a[1]);
            default: throw new FormatException($"Unknown function '{name}'.");
        }
    }

    private static void Require(List<long> args, int count, string name)
    {
        if (args.Count != count)
            throw new FormatException($"{name} needs {count} arguments.");
    }

    public static long Gcd(long a, long b)
    {
        a = Math.Abs(a);
        b = Math.Abs(b);
        while (b != 0) (a, b) = (b, a % b);
        return a;
    }

    public static long Lcm(long a, long b)
    {
        if (a == 0 || b == 0) return 0;
        return Math.Abs(a / Gcd(a, b) * b);
    }

    public static long Mod(long a, long m)
    {
        if (m <= 0) throw new ArgumentException("Modulus must be positive.");
        return ((a % m) + m) % m;
    }

    public static long ModAdd(long a, long b, long m) => Mod(Mod(a, m) + Mod(b, m), m);

    public static long ModMul(long a, long b, long m) => Mod(Mod(a, m) * Mod(b, m), m);

    public static long ModPow(long a, long exp, long m)
    {
        if (exp < 0) throw new ArgumentException("Exponent must be non-negative.");
        long result = 1 % m;
        a = Mod(a, m);
        while (exp > 0)
        {
            if ((exp & 1) == 1) result = ModMul(result, a, m);
            a = ModMul(a, a, m);
            exp >>= 1;
        }
        return result;
    }

    public static long ModInverse(long a, long m)
    {
        long oldR = Mod(a, m), rr = m;
        long oldS = 1, ss = 0;

        while (rr != 0)
        {
            long q = oldR / rr;
            (oldR, rr) = (rr, oldR - q * rr);
            (oldS, ss) = (ss, oldS - q * ss);
        }

        if (oldR != 1)
            throw new ArgumentException("Inverse does not exist (a and m are not coprime).");
        return Mod(oldS, m);
    }
}