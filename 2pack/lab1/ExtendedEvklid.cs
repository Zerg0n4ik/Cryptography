using System.Numerics;

public static class ExtendedEvklid
{
    public static (BigInteger, BigInteger, BigInteger) ExtendedGCD(BigInteger a, BigInteger b)
    {
        if (b == 0)
        {
            return (a, 1, 0);
        }

        var (d, x, y) = ExtendedGCD(b, a % b);
        BigInteger newX = y;
        BigInteger newY = x - (a / b) * y;
        return (d, newX, newY);
    }
}
