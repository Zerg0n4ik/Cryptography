using System.Numerics;
using System;

public static class Evklid
{
    public static BigInteger GCD(BigInteger x, BigInteger y)
    {
        x = BigInteger.Abs(x);
        y = BigInteger.Abs(y);

        if (x == 0) return y;
        if (y == 0) return x;
        if (x == y) return x;

        BigInteger numerator;
        BigInteger denominator;

        if (x > y)
        {
            numerator = x;
            denominator = y;
        }
        else
        {
            numerator = y;
            denominator = x;
        }

        while (true)
        {
            BigInteger new_denominator = numerator % denominator;

            if (new_denominator == 0)
            {
                return denominator;
            }

            numerator = denominator;
            denominator = new_denominator;
        }
    }
}
