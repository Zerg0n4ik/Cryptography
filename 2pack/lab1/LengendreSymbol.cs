using System.Numerics;
public static class LegendreSymbol
{
    public static int Compute(BigInteger a, BigInteger p)
    {
        if (p <= 2 || a < 0 || a >= p)
            throw new ArgumentException("Ошибочный ввод.");
        BigInteger exponent = (p - 1) / 2;
        BigInteger result = ModulusPower.ModPow(a, exponent, p);
        if (result == 1)
            return 1;
        else if (result == p - 1)
            return -1;
        else
            return 0;
    }
}
