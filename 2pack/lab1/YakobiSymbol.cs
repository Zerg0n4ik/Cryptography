using System.Numerics;
public static class YakobiSymbol
{
    public static int Compute(BigInteger a, BigInteger n)
    {
        if (n <= 0 || n % 2 == 0)
        {
            throw new ArgumentException("n должно быть положительным нечетным числом.");
        }

        int result = 1;

        a = a % n;
        if (a < 0)
        {
            a += n;
        }

        while (a != 0 && a != 1)
        {
            if (a % 2 == 0)
            {
                a /= 2;

                int nMod8 = (int)(n % 8);
                if (nMod8 == 3 || nMod8 == 5)
                {
                    result = -result;
                }
            }
            else
            {
                if (a % 4 == 3 && n % 4 == 3)
                {
                    result = -result;
                }

                BigInteger temp = a;
                a = n % a;
                n = temp;
            }
        }

        if (n == 1 || a == 1)
        {
            return result;
        }

        return 0;
    }
}
