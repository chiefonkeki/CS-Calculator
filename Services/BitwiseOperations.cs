using System.Numerics;

namespace CSculator.Services;

public static class BitwiseOperations
{
    public const int BitLength = 32;

    private static readonly BigInteger Modulus = BigInteger.One << BitLength;
    private static readonly BigInteger HalfRange = Modulus >> 1;

    // Wraps any integer into the signed 32-bit range (two's complement)
    public static BigInteger Wrap(BigInteger value)
    {
        var pattern = value & (Modulus - 1);
        return pattern >= HalfRange ? pattern - Modulus : pattern;
    }

    public static BigInteger And(BigInteger a, BigInteger b) => Wrap(a & b);
    public static BigInteger Or(BigInteger a, BigInteger b) => Wrap(a | b);
    public static BigInteger Xor(BigInteger a, BigInteger b) => Wrap(a ^ b);
    public static BigInteger Not(BigInteger a) => Wrap(~a);
    public static BigInteger Nand(BigInteger a, BigInteger b) => Not(And(a, b));
    public static BigInteger Nor(BigInteger a, BigInteger b) => Not(Or(a, b));

    public static BigInteger ShiftLeft(BigInteger a, BigInteger count) => Wrap(a << ShiftAmount(count));
    public static BigInteger ShiftRight(BigInteger a, BigInteger count) => Wrap(a >> ShiftAmount(count));

    public static BigInteger TwosComplement(BigInteger a) => Wrap(-a);

    private static int ShiftAmount(BigInteger count)
    {
        if (count < 0) throw new FormatException("Shift amount cannot be negative.");
        return count > BitLength ? BitLength : (int)count;
    }
}