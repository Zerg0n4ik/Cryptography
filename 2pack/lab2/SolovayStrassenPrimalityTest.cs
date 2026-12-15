using System.Numerics;
namespace SecondPack.Lab2;

public sealed class SolovayStrassenPrimalityTest : ProbabilisticPrimalityTest
{
    protected override double GetRoundErrorBound(BigInteger number) => 0.5;

    protected override bool PassesRound(BigInteger number, BigInteger baseValue)
    {
        int jacobi = YakobiSymbol.Compute(baseValue, number);
        if (jacobi == 0)
            return false;

        BigInteger expected = jacobi == -1 ? number - 1 : jacobi;
        BigInteger power = ModulusPower.ModPow(baseValue, (number - 1) / 2, number);
        return power == expected;
    }
}


