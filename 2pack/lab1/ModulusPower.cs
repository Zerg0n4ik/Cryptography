using System;
using System.Numerics;

public static class ModulusPower
{
    public static BigInteger ModPow(BigInteger baseValue, BigInteger exponent, BigInteger modulus)
    {
        BigInteger result = 1;
        BigInteger baseMod = baseValue % modulus;
        while (exponent > 0)
        {
            if ((exponent & 1) == 1)
                result = result * baseMod % modulus;
            baseMod = baseMod * baseMod % modulus;
            exponent >>= 1;
        }
        return result;
    }
}
