using System;
using System.Numerics;
using System.Security.Cryptography;
using SecondPack.Lab2;

namespace SecondPack.Lab3;

public sealed class RsaService
{
    public enum PrimalityTestKind
    {
        Fermat,
        SolovayStrassen,
        MillerRabin
    }

    public sealed record PublicKey(BigInteger n, BigInteger e);
    public sealed record PrivateKey(BigInteger n, BigInteger d);
    public sealed record KeyPair(PublicKey Public, PrivateKey Private);

    public KeyGenerationService KeyGenerator { get; }
    public KeyPair Keys { get; private set; }

    public RsaService(PrimalityTestKind testKind, double minimumProbability, int primeBitLength)
    {
        KeyGenerator = new KeyGenerationService(testKind, minimumProbability, primeBitLength);
        Keys = KeyGenerator.Generate();
    }

    public KeyPair GenerateNewKeyPair()
    {
        KeyPair next = KeyGenerator.Generate();
        Keys = next;
        return next;
    }

    public BigInteger Encrypt(BigInteger m)
    {
        return Transform(m, Keys.Public.e, Keys.Public.n);
    }

    public BigInteger Decrypt(BigInteger c)
    {
        return Transform(c, Keys.Private.d, Keys.Private.n);
    }

    private static BigInteger Transform(BigInteger value, BigInteger exponent, BigInteger n)
    {
        if (value < 0 || value >= n)
            throw new ArgumentOutOfRangeException(nameof(value), "Значение должно быть от 0 до n - 1.");
        return ModulusPower.ModPow(value, exponent, n);
    }

    public sealed class KeyGenerationService
    {
        private readonly IPrimalityTest primalityTest;

        public PrimalityTestKind TestKind { get; }
        public double MinimumProbability { get; }
        public int PrimeBitLength { get; }

        public KeyGenerationService(PrimalityTestKind testKind, double minimumProbability, int primeBitLength)
        {
            if (!Enum.IsDefined(testKind))
                throw new ArgumentOutOfRangeException(nameof(testKind));
            if (!(minimumProbability >= 0.5 && minimumProbability < 1))
                throw new ArgumentOutOfRangeException(nameof(minimumProbability));
            if (primeBitLength < 16 || primeBitLength > 4096)
                throw new ArgumentOutOfRangeException(nameof(primeBitLength), "Допустимо от 16 до 4096 бит.");
            TestKind = testKind;
            MinimumProbability = minimumProbability;
            PrimeBitLength = primeBitLength;
            primalityTest = testKind switch
            {
                PrimalityTestKind.Fermat => new FermatPrimalityTest(),
                PrimalityTestKind.SolovayStrassen => new SolovayStrassenPrimalityTest(),
                PrimalityTestKind.MillerRabin => new MillerRabinPrimalityTest(),
                _ => throw new ArgumentOutOfRangeException(nameof(testKind))
            };
        }

        public KeyPair Generate()
        {
            BigInteger e = 65537;
            BigInteger p = GeneratePrime(e);
            while (true)
            {
                BigInteger q = GeneratePrime(e);
                if (BigInteger.Abs(p - q) < (BigInteger.One << (PrimeBitLength - 3)))
                    continue;

                BigInteger n = p * q;
                BigInteger phi = EulerFunction.TheoremOfArithmeticCompute(n, new[] { p, q });
                BigInteger d = ModularInverse(e, phi);
                if (d * d <= n)
                    continue;

                return new KeyPair(new PublicKey(n, e), new PrivateKey(n, d));
            }
        }

        private BigInteger GeneratePrime(BigInteger e)
        {
            byte[] bytes = new byte[(PrimeBitLength + 7) / 8];
            int unusedBits = bytes.Length * 8 - PrimeBitLength;
            while (true)
            {
                RandomNumberGenerator.Fill(bytes);
                bytes[0] &= (byte)(255 >> unusedBits);
                bytes[0] |= (byte)(1 << (7 - unusedBits));
                bytes[^1] |= 1;
                BigInteger candidate = new BigInteger(bytes, isUnsigned: true, isBigEndian: true);
                if (Evklid.GCD(candidate - 1, e) != 1)
                    continue;
                if (candidate % 3 == 0 || candidate % 5 == 0 || candidate % 7 == 0)
                    continue;
                if (primalityTest.IsProbablyPrime(candidate, MinimumProbability))
                    return candidate;
            }
        }

        private static BigInteger ModularInverse(BigInteger e, BigInteger phi)
        {
            var (gcd, x, y) = ExtendedEvklid.ExtendedGCD(e, phi);
            if (gcd != 1)
                throw new ArithmeticException("Обратный элемент не существует.");
            return (x % phi + phi) % phi;
        }
    }
}

