using System;
using System.Numerics;

namespace SecondPack.Lab2;

public sealed class FermatPrimalityTest : ProbabilisticPrimalityTest
{
    protected override double GetRoundErrorBound(BigInteger number)
    {
        double witnessProbability = (Math.Sqrt((double)number) - 1) / ((double)number - 3);
        return 1 - witnessProbability;
    }

    protected override bool PassesRound(BigInteger number, BigInteger baseValue)
    {
        return ModulusPower.ModPow(baseValue, number - 1, number) == 1;
    }
}
