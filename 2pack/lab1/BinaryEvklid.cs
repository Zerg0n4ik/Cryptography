using System.Numerics;

public static class BinaryEvklid
{
    public static BigInteger GCD(BigInteger first, BigInteger second)
    {
        BigInteger a = BigInteger.Abs(first);
        BigInteger b = BigInteger.Abs(second);

        if (a == 0) return b;
        if (b == 0) return a;

        int commonPowerOfTwo = 0;
        while (((a | b) & 1) == 0)
        {
            a >>= 1;
            b >>= 1;
            commonPowerOfTwo++;
        }

        while ((a & 1) == 0)
            a >>= 1;

        do
        {
            while ((b & 1) == 0)
                b >>= 1;

            if (a > b)
                (a, b) = (b, a);

            b -= a;
        }
        while (b != 0);

        return a << commonPowerOfTwo;
    }
}

