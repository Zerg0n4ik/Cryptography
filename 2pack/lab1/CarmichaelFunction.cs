using System;
using System.Numerics;

public static class CarmichaelFunction
{
    public static BigInteger Compute(BigInteger n)
    {
        if (n <= 0)
            throw new ArgumentException("n должно быть положительным числом.", nameof(n));

        if (n == 1)
            return 1;

        BigInteger remaining = n;
        BigInteger result = 1;

        for (BigInteger prime = 2; prime * prime <= remaining; prime++)
        {
            if (remaining % prime != 0)
                continue;

            int exponent = 0;
            BigInteger primePower = 1;
            while (remaining % prime == 0)
            {
                remaining /= prime;
                primePower *= prime;
                exponent++;
            }

            BigInteger lambdaPrimePower;
            if (prime == 2)
            {
                lambdaPrimePower = exponent == 1 ? 1 :
                    exponent == 2 ? 2 : primePower / 4;
            }
            else
            {
                lambdaPrimePower = primePower / prime * (prime - 1);
            }

            result = LeastCommonMultiple(result, lambdaPrimePower);
        }

        if (remaining > 1)
        {
            BigInteger lambdaPrime = remaining - 1;
            result = LeastCommonMultiple(result, lambdaPrime);
        }

        return result;
    }

    private static BigInteger LeastCommonMultiple(BigInteger a, BigInteger b)
    {
        return a / Evklid.GCD(a, b) * b;
    }
}
