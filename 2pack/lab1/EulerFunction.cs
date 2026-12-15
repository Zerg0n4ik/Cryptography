using System;
using System.Collections.Generic;
using System.Numerics;

public static class EulerFunction
{
    public static BigInteger DefaultCompute(BigInteger n)
    {
        if (n <= 0)
            throw new ArgumentException("n должно быть положительным числом.", nameof(n));

        BigInteger count = 0;

        for (BigInteger k = 1; k <= n; k++)
        {
            if (Evklid.GCD(k, n) == 1)
                count++;
        }

        return count;
    }

    public static BigInteger FourierCompute(BigInteger n)
    {
        if (n <= 0)
            throw new ArgumentException("n должно быть положительным числом.", nameof(n));

        double length = (double)n;
        double sum = 0;
        double correction = 0;

        for (BigInteger k = 1; k <= n; k++)
        {
            double angle = 2 * Math.PI * ((double)k / length);
            double term = (double)Evklid.GCD(k, n) * Math.Cos(angle);

            double adjustedTerm = term - correction;
            double nextSum = sum + adjustedTerm;
            correction = (nextSum - sum) - adjustedTerm;
            sum = nextSum;
        }

        return new BigInteger(Math.Round(sum));
    }

    private static BigInteger[] GetPrimeFactors(BigInteger n)
    {
        var factors = new List<BigInteger>();
        BigInteger remaining = n;

        for (BigInteger i = 2; i * i <= remaining; i++)
        {
            if (remaining % i == 0)
            {
                factors.Add(i);
                while (remaining % i == 0)
                    remaining /= i;
            }
        }

        if (remaining > 1)
            factors.Add(remaining);

        return factors.ToArray();
    }

    public static BigInteger TheoremОfАrithmeticCompute(BigInteger n)
    {
        if (n <= 0)
            throw new ArgumentException("n должно быть положительным числом.", nameof(n));

        return TheoremOfArithmeticCompute(n, GetPrimeFactors(n));
    }

    public static BigInteger TheoremOfArithmeticCompute(BigInteger n, BigInteger[] primeFactors)
    {
        if (n <= 0)
            throw new ArgumentOutOfRangeException(nameof(n));
        ArgumentNullException.ThrowIfNull(primeFactors);
        BigInteger result = n;
        for (int i = 0; i < primeFactors.Length; i++)
        {
            result = result / primeFactors[i] * (primeFactors[i] - 1);
        }
        return result;
    }


}

