using System.Numerics;

namespace SecondPack.Lab2;

public interface IPrimalityTest
{
    bool IsProbablyPrime(BigInteger number, double minimumProbability);
}
