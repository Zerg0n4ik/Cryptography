using System;
using System.Numerics;

namespace SecondPack.Lab2;

public abstract class ProbabilisticPrimalityTest : IPrimalityTest
{
    public bool IsProbablyPrime(BigInteger number, double minimumProbability)
    {
        if (!(minimumProbability >= 0.5 && minimumProbability < 1))
            throw new ArgumentOutOfRangeException(nameof(minimumProbability),
                "Вероятность должна быть в диапазоне [0.5, 1).");

        if (number < 2)
            return false;
        if (number == 2 || number == 3)
            return true;
        if (number % 2 == 0)
            return false;

        double roundError = GetRoundErrorBound(number);
        BigInteger rounds = new BigInteger(Math.Ceiling(
            Math.Log(1 - minimumProbability) / Math.Log(roundError)));

        for (BigInteger i = 0; i < rounds; i++)
        {
            BigInteger baseValue = NextBase(number);
            if (!PassesRound(number, baseValue))
                return false;
        }

        return true;
    }

    private static BigInteger NextBase(BigInteger number)
    {
        BigInteger count = number - 3;
        byte[] bytes = (count - 1).ToByteArray(isUnsigned: true, isBigEndian: true);
        int unusedBits = bytes.Length * 8 - (int)(count - 1).GetBitLength();
        BigInteger value;
        do
        {
            Random.Shared.NextBytes(bytes);
            bytes[0] &= (byte)(255 >> unusedBits);
            value = new BigInteger(bytes, isUnsigned: true, isBigEndian: true);
        }
        while (value >= count);
        return value + 2;
    }

    protected abstract double GetRoundErrorBound(BigInteger number);
    protected abstract bool PassesRound(BigInteger number, BigInteger baseValue);
}
