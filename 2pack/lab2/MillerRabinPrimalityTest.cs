using System.Numerics;
namespace SecondPack.Lab2;

public sealed class MillerRabinPrimalityTest : ProbabilisticPrimalityTest
{
    protected override double GetRoundErrorBound(BigInteger number) => 0.25;

    protected override bool PassesRound(BigInteger number, BigInteger baseValue)
    {
        BigInteger d = number - 1;
        int s = 0;
        while (d % 2 == 0)
        {
            d /= 2;
            s++;
        }

        BigInteger power = ModulusPower.ModPow(baseValue, d, number);
        if (power == 1 || power == number - 1)
            return true;

        for (int i = 1; i < s; i++)
        {
            power = ModulusPower.ModPow(power, 2, number);
            if (power == number - 1)
                return true;
            if (power == 1)
                return false;
        }

        return false;
    }
}


