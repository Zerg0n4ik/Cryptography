using System;

public class FeistelNetwork : IRoundEncryption
{
    private readonly IKeyExpansion _keyExpansion;
    private readonly IRoundEncryption _roundEncryption;
    private readonly int _rounds;

    public FeistelNetwork(
        IKeyExpansion keyExpansion,
        IRoundEncryption roundEncryption,
        int rounds = 16)
    {
        _keyExpansion = keyExpansion ?? throw new ArgumentNullException(nameof(keyExpansion));
        _roundEncryption = roundEncryption ?? throw new ArgumentNullException(nameof(roundEncryption));

        if (rounds <= 0)
            throw new ArgumentOutOfRangeException(nameof(rounds), "Количество раундов должно быть положительным.");

        _rounds = rounds;
    }

    public virtual int BlockSize => 8;

    public byte[] RoundEncription(byte[] data, byte[] key)
    {
        if (data == null) throw new ArgumentNullException(nameof(data));
        if (key == null) throw new ArgumentNullException(nameof(key));
        if (data.Length != BlockSize)
            throw new ArgumentException($"Длина блока должна быть {BlockSize} байт.", nameof(data));

        byte[][] roundKeys = _keyExpansion.Expand(key);
        if (roundKeys == null || roundKeys.Length < _rounds)
            throw new InvalidOperationException("Недостаточно раундовых ключей для заданного количества раундов.");

        int half = BlockSize / 2;

        byte[] left = new byte[half];
        byte[] right = new byte[half];
        Array.Copy(data, 0, left, 0, half);
        Array.Copy(data, half, right, 0, half);

        for (int i = 0; i < _rounds; i++)
        {
            byte[] fResult = _roundEncryption.RoundEncription(right, roundKeys[i]);

            if (fResult == null || fResult.Length != half)
                throw new InvalidOperationException("Раундовая функция вернула блок неверной длины.");

            byte[] newRight = Xor(left, fResult);

            left = right;
            right = newRight;
        }

        byte[] result = new byte[BlockSize];
        Array.Copy(right, 0, result, 0, half);
        Array.Copy(left, 0, result, half, half);
        return result;
    }

    private static byte[] Xor(byte[] a, byte[] b)
    {
        if (a.Length != b.Length)
            throw new ArgumentException("Длины массивов должны совпадать.");

        byte[] result = new byte[a.Length];
        for (int i = 0; i < a.Length; i++)
            result[i] = (byte)(a[i] ^ b[i]);
        return result;
    }
}