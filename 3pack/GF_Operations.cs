public static class GF_Operations
{
    public const byte AesModulus = 0x1B;

    public static byte GF_Add(byte a, byte b)
    {
        return (byte)(a ^ b);
    }

    public static byte GF_Multiply(byte a, byte b)
    {
        return Multiply(a, b, AesModulus);
    }

    public static byte GF_Multiply(byte a, byte b, byte modulus)
    {
        ValidateModulus(modulus);
        return Multiply(a, b, modulus);
    }

    private static byte Multiply(byte a, byte b, byte modulus)
    {
        byte result = 0;
        while (b > 0)
        {
            if ((b & 1) != 0)
                result = GF_Add(result, a);
            a = (byte)((a << 1) ^ ((a & 0x80) != 0 ? modulus : 0));
            b >>= 1;
        }
        return result;
    }

    public static byte GF_Inverse(byte a)
    {
        return Inverse(a, AesModulus);
    }

    public static byte GF_Inverse(byte a, byte modulus)
    {
        ValidateModulus(modulus);
        return Inverse(a, modulus);
    }

    private static byte Inverse(byte a, byte modulus)
    {
        if (a == 0)
            throw new ArgumentException("Ноль не имеет обратного элемента");

        for (int b = 1; b < 256; b++)
        {
            if (Multiply(a, (byte)b, modulus) == 1)
                return (byte)b;
        }

        throw new Exception("Обратный элемент не найден");
    }

    internal static void ValidateModulus(byte modulus)
    {
        if (modulus != AesModulus && !IsIrreducible(0x100 | modulus))
            throw new ArgumentException("Модуль должен быть неприводимым.", nameof(modulus));
    }

    public static int GetDegree(int polynomial)
    {
        int degree = -1;

        while (polynomial > 0)
        {
            polynomial >>= 1;
            degree++;
        }

        return degree;
    }

    public static int PolynomialRemainder(int a, int b)
    {
        if (b == 0)
            throw new DivideByZeroException();

        while (GetDegree(a) >= GetDegree(b))
        {
            int shift = GetDegree(a) - GetDegree(b);

            a ^= b << shift;
        }

        return a;
    }

    public static bool IsIrreducible(int polynomial)
    {
        if (GetDegree(polynomial) != 8)
            return false;

        for (int divisor = 2; divisor <= 31; divisor++)
        {
            if (PolynomialRemainder(polynomial, divisor) == 0)
                return false;
        }

        return true;
    }

    public static List<int> GetAllIrreducible()
    {
        List<int> result = new List<int>();

        for (int i = 257; i <= 511; i += 2)
        {
            if (IsIrreducible(i))
                result.Add(i);
        }

        return result;
    }

    public static List<int> FactorPolynomial(int polynomial)
    {
        if (polynomial <= 0)
            throw new ArgumentOutOfRangeException(nameof(polynomial), "Ожидается ненулевой двоичный полином.");

        List<int> factors = new List<int>();
        for (int divisor = 2; GetDegree(divisor) <= GetDegree(polynomial) / 2; divisor++)
        {
            while (PolynomialRemainder(polynomial, divisor) == 0)
            {
                factors.Add(divisor);
                int quotient = 0;
                int remainder = polynomial;
                int divisorDegree = GetDegree(divisor);
                while (remainder != 0)
                {
                    int shift = GetDegree(remainder) - divisorDegree;
                    quotient ^= 1 << shift;
                    remainder ^= divisor << shift;
                }

                polynomial = quotient;
            }
        }

        if (polynomial > 1)
            factors.Add(polynomial);

        return factors;
    }
}

