public sealed class RijndaelCipher : ISymmetricCode, IKeyExpansion, IRoundEncryption
{
    public const byte AesModulus = GF_Operations.AesModulus;

    private const int WordSize = 4;
    private static readonly int[] RotWordBits = ExpandBytePermutation([1, 2, 3, 0]);
    private readonly byte _modulus;
    private readonly int _columns;
    private readonly int[] _shiftRowsBits;
    private readonly int[] _inverseShiftRowsBits;
    private readonly Lazy<byte[]> _sBox;
    private readonly Lazy<byte[]> _inverseSBox;
    private Lazy<byte[][]>? _roundKeys;

    public RijndaelCipher(int blockSize = 16, byte modulus = AesModulus)
    {
        if (blockSize is not (16 or 24 or 32))
            throw new ArgumentOutOfRangeException(nameof(blockSize), "Блок Rijndael должен иметь длину 16, 24 или 32 байта.");

        GF_Operations.ValidateModulus(modulus);

        BlockSize = blockSize;
        _columns = blockSize / WordSize;
        _modulus = modulus;
        _shiftRowsBits = BuildShiftRowsPermutation(inverse: false);
        _inverseShiftRowsBits = BuildShiftRowsPermutation(inverse: true);
        _sBox = new Lazy<byte[]>(BuildSBox);
        _inverseSBox = new Lazy<byte[]>(BuildInverseSBox);
    }

    public int BlockSize { get; }

    public byte[] Key(byte[] key)
    {
        ValidateKey(key);
        byte[] copy = (byte[])key.Clone();
        Volatile.Write(ref _roundKeys, new Lazy<byte[][]>(() => Expand(copy)));
        return (byte[])copy.Clone();
    }

    public byte[][] Expand(byte[] key)
    {
        ValidateKey(key);
        int keyWords = key.Length / WordSize;
        int rounds = Math.Max(_columns, keyWords) + 6;
        byte[] schedule = new byte[(rounds + 1) * BlockSize];
        key.CopyTo(schedule, 0);

        byte[] sBox = _sBox.Value;
        byte roundConstant = 1;
        byte[] word = new byte[WordSize];
        for (int i = keyWords; i < schedule.Length / WordSize; i++)
        {
            schedule.AsSpan((i - 1) * WordSize, WordSize).CopyTo(word);
            if (i % keyWords == 0)
            {
                word = PBoxStuff.PBox(word, RotWordBits, 0, BitOrder.FbFirst);
                Substitute(word, sBox);
                word[0] = GF_Operations.GF_Add(word[0], roundConstant);
                roundConstant = GF_Operations.GF_Multiply(roundConstant, 0x02, _modulus);
            }
            else if (keyWords == 8 && i % keyWords == 4)
            {
                Substitute(word, sBox);
            }

            int previous = (i - keyWords) * WordSize;
            for (int row = 0; row < WordSize; row++)
                schedule[i * WordSize + row] = GF_Operations.GF_Add(schedule[previous + row], word[row]);
        }

        byte[][] keys = new byte[rounds + 1][];
        for (int round = 0; round < keys.Length; round++)
            keys[round] = schedule.AsSpan(round * BlockSize, BlockSize).ToArray();
        return keys;
    }

    public byte[] RoundEncription(byte[] data, byte[] key)
    {
        byte[] state = CopyBlock(data);
        ArgumentNullException.ThrowIfNull(key);
        if (key.Length != BlockSize)
            throw new ArgumentException("Раундовый ключ должен иметь длину блока.", nameof(key));

        return EncryptRound(state, key, _sBox.Value, finalRound: false);
    }

    public byte[] Encription(byte[] data)
    {
        byte[] state = CopyBlock(data);
        byte[][] keys = GetRoundKeys();
        byte[] sBox = _sBox.Value;

        AddRoundKey(state, keys[0]);
        for (int round = 1; round < keys.Length; round++)
            state = EncryptRound(state, keys[round], sBox, finalRound: round == keys.Length - 1);
        return state;
    }

    public byte[] Decription(byte[] data)
    {
        byte[] state = CopyBlock(data);
        byte[][] keys = GetRoundKeys();
        byte[] inverseSBox = _inverseSBox.Value;

        AddRoundKey(state, keys[^1]);
        for (int round = keys.Length - 2; round >= 0; round--)
        {
            state = PBoxStuff.PBox(state, _inverseShiftRowsBits, 0, BitOrder.FbFirst);
            Substitute(state, inverseSBox);
            AddRoundKey(state, keys[round]);
            if (round != 0)
                MixColumns(state, inverse: true);
        }
        return state;
    }

    private byte[] EncryptRound(byte[] state, ReadOnlySpan<byte> key, byte[] sBox, bool finalRound)
    {
        Substitute(state, sBox);
        state = PBoxStuff.PBox(state, _shiftRowsBits, 0, BitOrder.FbFirst);
        if (!finalRound)
            MixColumns(state, inverse: false);
        AddRoundKey(state, key);
        return state;
    }

    private int[] BuildShiftRowsPermutation(bool inverse)
    {
        ReadOnlySpan<int> shifts = _columns == 8 ? [0, 1, 3, 4] : [0, 1, 2, 3];
        Span<int> sourceBytes = stackalloc int[BlockSize];
        for (int column = 0; column < _columns; column++)
        {
            for (int row = 0; row < WordSize; row++)
            {
                int shift = inverse ? _columns - shifts[row] : shifts[row];
                int sourceColumn = (column + shift) % _columns;
                sourceBytes[column * WordSize + row] = sourceColumn * WordSize + row;
            }
        }
        return ExpandBytePermutation(sourceBytes);
    }

    private static int[] ExpandBytePermutation(ReadOnlySpan<int> sourceBytes)
    {
        int[] sourceBits = new int[sourceBytes.Length * 8];
        for (int destination = 0; destination < sourceBytes.Length; destination++)
        {
            for (int bit = 0; bit < 8; bit++)
                sourceBits[destination * 8 + bit] = sourceBytes[destination] * 8 + bit;
        }
        return sourceBits;
    }

    private void MixColumns(Span<byte> state, bool inverse)
    {
        ReadOnlySpan<byte> coefficients = inverse ? [0x0E, 0x0B, 0x0D, 0x09] : [0x02, 0x03, 0x01, 0x01];
        Span<byte> column = stackalloc byte[WordSize];
        for (int offset = 0; offset < state.Length; offset += WordSize)
        {
            state.Slice(offset, WordSize).CopyTo(column);
            for (int row = 0; row < WordSize; row++)
            {
                byte sum = 0;
                for (int k = 0; k < WordSize; k++)
                {
                    byte coefficient = coefficients[(k + WordSize - row) % WordSize];
                    byte product = GF_Operations.GF_Multiply(coefficient, column[k], _modulus);
                    sum = GF_Operations.GF_Add(sum, product);
                }
                state[offset + row] = sum;
            }
        }
    }

    private byte[] BuildSBox()
    {
        byte[] box = new byte[256];
        for (int i = 0; i < box.Length; i++)
        {
            byte value = i == 0 ? (byte)0 : GF_Operations.GF_Inverse((byte)i, _modulus);
            box[i] = (byte)(value ^ RotateLeft(value, 1) ^ RotateLeft(value, 2)
                ^ RotateLeft(value, 3) ^ RotateLeft(value, 4) ^ 0x63);
        }
        return box;
    }

    private byte[] BuildInverseSBox()
    {
        byte[] box = new byte[256];
        for (int i = 0; i < box.Length; i++)
        {
            byte value = (byte)i;
            byte beforeAffine = (byte)(RotateLeft(value, 1) ^ RotateLeft(value, 3)
                ^ RotateLeft(value, 6) ^ 0x05);
            box[i] = beforeAffine == 0 ? (byte)0 : GF_Operations.GF_Inverse(beforeAffine, _modulus);
        }
        return box;
    }

    private static byte RotateLeft(byte value, int shift)
    {
        return (byte)((value << shift) | (value >> (8 - shift)));
    }

    private static void Substitute(Span<byte> bytes, byte[] box)
    {
        for (int i = 0; i < bytes.Length; i++)
            bytes[i] = box[bytes[i]];
    }

    private static void AddRoundKey(Span<byte> state, ReadOnlySpan<byte> key)
    {
        for (int i = 0; i < state.Length; i++)
            state[i] = GF_Operations.GF_Add(state[i], key[i]);
    }

    private byte[] CopyBlock(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Length != BlockSize)
            throw new ArgumentException($"Блок Rijndael должен содержать {BlockSize} байт.", nameof(data));
        return (byte[])data.Clone();
    }

    private byte[][] GetRoundKeys()
    {
        return (Volatile.Read(ref _roundKeys) ?? throw new InvalidOperationException("Ключ не задан.")).Value;
    }

    private static void ValidateKey(byte[] key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (key.Length is not (16 or 24 or 32))
            throw new ArgumentException("Ключ Rijndael должен иметь длину 16, 24 или 32 байта.", nameof(key));
    }
}
