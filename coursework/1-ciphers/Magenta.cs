namespace Coursework.Ciphers;

public sealed class Magenta : ISymmetricCipher
{
    private static readonly byte[] SBox = BuildSBox();
    private readonly byte[] key;
    private readonly FeistelNetwork network;

    public Magenta(ReadOnlySpan<byte> key)
    {
        byte[] roundKeyParts = key.Length switch
        {
            16 => [0, 0, 1, 1, 0, 0],
            24 => [0, 1, 2, 2, 1, 0],
            32 => [0, 1, 2, 3, 3, 2, 1, 0],
            _ => throw new ArgumentException("MAGENTA requires a 16-, 24-, or 32-byte key.", nameof(key))
        };
        this.key = key.ToArray();
        network = new MagentaNetwork(roundKeyParts);
    }

    public int BlockSize => 16;

    public void EncryptBlock(ReadOnlySpan<byte> plaintext, Span<byte> ciphertext) =>
        Transform(plaintext, ciphertext, decrypt: false);

    public void DecryptBlock(ReadOnlySpan<byte> ciphertext, Span<byte> plaintext) =>
        Transform(ciphertext, plaintext, decrypt: true);

    private void Transform(ReadOnlySpan<byte> input, Span<byte> output, bool decrypt)
    {
        if (input.Length != BlockSize || output.Length != BlockSize)
            throw new ArgumentException("MAGENTA requires exact 16-byte input and output blocks.");

        byte[] block = input.ToArray();
        if (decrypt)
            CopySwapped(input, block);

        byte[] result = network.RoundEncription(block, key);
        if (decrypt)
            result.AsSpan().CopyTo(output);
        else
            CopySwapped(result, output);
    }

    private static void CopySwapped(ReadOnlySpan<byte> input, Span<byte> output)
    {
        input[8..].CopyTo(output);
        input[..8].CopyTo(output[8..]);
    }

    private static void Permute(Span<byte> block)
    {
        Span<byte> next = stackalloc byte[16];
        for (int stage = 0; stage < 4; stage++)
        {
            for (int i = 0; i < 8; i++)
            {
                byte first = block[i];
                byte second = block[i + 8];
                next[2 * i] = SBox[first ^ SBox[second]];
                next[2 * i + 1] = SBox[second ^ SBox[first]];
            }
            next.CopyTo(block);
        }
    }

    private static byte[] BuildSBox()
    {
        var table = new byte[256];
        int value = 1;
        for (int i = 0; i < 255; i++)
        {
            table[i] = (byte)value;
            value <<= 1;
            if ((value & 0x100) != 0)
                value ^= 0x165;
        }
        return table;
    }

    private sealed class MagentaNetwork(byte[] roundKeyParts)
        : FeistelNetwork(new MagentaKeyExpansion(roundKeyParts), new MagentaRound(), roundKeyParts.Length)
    {
        public override int BlockSize => 16;
    }

    private sealed class MagentaKeyExpansion(byte[] roundKeyParts) : IKeyExpansion
    {
        public byte[][] Expand(byte[] fullKey)
        {
            var roundKeys = new byte[roundKeyParts.Length][];
            for (int i = 0; i < roundKeys.Length; i++)
                roundKeys[i] = fullKey.AsSpan(roundKeyParts[i] * 8, 8).ToArray();
            return roundKeys;
        }
    }

    private sealed class MagentaRound : IRoundEncryption
    {
        public byte[] RoundEncription(byte[] right, byte[] roundKey)
        {
            Span<byte> mixed = stackalloc byte[16];
            Span<byte> nextInput = stackalloc byte[16];
            right.AsSpan().CopyTo(mixed);
            roundKey.AsSpan().CopyTo(mixed[8..]);

            Permute(mixed);
            for (int iteration = 1; iteration < 3; iteration++)
            {
                for (int i = 0; i < 8; i++)
                {
                    nextInput[i] = (byte)(right[i] ^ mixed[2 * i]);
                    nextInput[i + 8] = (byte)(roundKey[i] ^ mixed[2 * i + 1]);
                }
                Permute(nextInput);
                nextInput.CopyTo(mixed);
            }

            var result = new byte[8];
            for (int i = 0; i < result.Length; i++)
                result[i] = mixed[2 * i];
            return result;
        }
    }
}
