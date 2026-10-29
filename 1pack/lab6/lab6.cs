using System;

public class DealDesAdapter : IRoundEncryption
{
    private readonly DesFeistel _des = new DesFeistel();

    public byte[] RoundEncription(byte[] data, byte[] key)
    {
        if (data == null) throw new ArgumentNullException(nameof(data));
        if (key == null) throw new ArgumentNullException(nameof(key));
        if (data.Length != 8)
            throw new ArgumentException("Раундовая функция DEAL принимает блок 8 байт.", nameof(data));
        if (key.Length != 8)
            throw new ArgumentException("Ключ раунда DEAL должен быть 8 байт.", nameof(key));

        return _des.EncryptDes(data, key);
    }
}

public class DealKeyExpansion : IKeyExpansion
{
    private static readonly byte[] ScheduleDesKey =
    {
        0x01, 0x23, 0x45, 0x67, 0x89, 0xAB, 0xCD, 0xEF
    };

    private readonly IRoundEncryption _des;
    private readonly bool _reverse;

    public DealKeyExpansion(IRoundEncryption des, bool reverse = false)
    {
        _des = des ?? throw new ArgumentNullException(nameof(des));
        _reverse = reverse;
    }

    public byte[][] Expand(byte[] key)
    {
        if (key == null) throw new ArgumentNullException(nameof(key));
        if (key.Length != 16 && key.Length != 24 && key.Length != 32)
            throw new ArgumentException("Ключ DEAL должен иметь длину 16, 24 или 32 байта.", nameof(key));

        int keyParts = key.Length / 8;
        int rounds = key.Length == 32 ? 8 : 6;
        byte[][] roundKeys = new byte[rounds][];

        byte[] firstPart = new byte[8];
        Array.Copy(key, 0, firstPart, 0, 8);
        roundKeys[0] = _des.RoundEncription(firstPart, ScheduleDesKey);

        for (int i = 1; i < rounds; i++)
        {
            byte[] input = new byte[8];
            int keyOffset = (i % keyParts) * 8;
            Array.Copy(key, keyOffset, input, 0, 8);

            for (int j = 0; j < 8; j++)
                input[j] ^= roundKeys[i - 1][j];

            int constantIndex = i - keyParts;
            if (constantIndex >= 0)
                input[7] ^= (byte)(1 << constantIndex);

            roundKeys[i] = _des.RoundEncription(input, ScheduleDesKey);
        }

        if (!_reverse)
            return roundKeys;

        byte[][] reversed = new byte[roundKeys.Length][];
        for (int i = 0; i < roundKeys.Length; i++)
            reversed[i] = roundKeys[roundKeys.Length - 1 - i];

        return reversed;
    }
}

public class DealFeistelNetwork : FeistelNetwork
{
    public DealFeistelNetwork(IKeyExpansion keyExpansion, IRoundEncryption roundEncryption, int rounds)
        : base(keyExpansion, roundEncryption, rounds)
    {
    }

    public override int BlockSize => 16;
}

public class DealCipher : ISymmetricCode
{
    private readonly DealDesAdapter _desAdapter;
    private byte[]? _key;

    public DealCipher()
    {
        _desAdapter = new DealDesAdapter();
    }

    public int BlockSize => 16;

    public byte[] Key(byte[] key)
    {
        if (key == null) throw new ArgumentNullException(nameof(key));
        if (key.Length != 16 && key.Length != 24 && key.Length != 32)
            throw new ArgumentException("Ключ DEAL должен иметь длину 16, 24 или 32 байта.", nameof(key));

        _key = (byte[])key.Clone();
        return (byte[])_key.Clone();
    }

    public byte[] Encription(byte[] data)
    {
        return Transform(data, false);
    }

    public byte[] Decription(byte[] data)
    {
        return Transform(data, true);
    }

    private byte[] Transform(byte[] data, bool reverseKeys)
    {
        if (data == null) throw new ArgumentNullException(nameof(data));
        if (data.Length != BlockSize)
            throw new ArgumentException("Блок DEAL должен быть 16 байт.", nameof(data));
        byte[] key = _key ?? throw new InvalidOperationException("Ключ DEAL не задан.");

        int rounds = key.Length == 32 ? 8 : 6;
        var keyExpansion = new DealKeyExpansion(_desAdapter, reverseKeys);
        var network = new DealFeistelNetwork(keyExpansion, _desAdapter, rounds);
        return network.RoundEncription(data, key);
    }
}
