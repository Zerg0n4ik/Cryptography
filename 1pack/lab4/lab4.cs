using System;

public static class DesTables
{
    public static readonly int[] IP =
    {
        58, 50, 42, 34, 26, 18, 10, 2,
        60, 52, 44, 36, 28, 20, 12, 4,
        62, 54, 46, 38, 30, 22, 14, 6,
        64, 56, 48, 40, 32, 24, 16, 8,
        57, 49, 41, 33, 25, 17, 9,  1,
        59, 51, 43, 35, 27, 19, 11, 3,
        61, 53, 45, 37, 29, 21, 13, 5,
        63, 55, 47, 39, 31, 23, 15, 7
    };

    public static readonly int[] IP_Inv =
    {
        40, 8, 48, 16, 56, 24, 64, 32,
        39, 7, 47, 15, 55, 23, 63, 31,
        38, 6, 46, 14, 54, 22, 62, 30,
        37, 5, 45, 13, 53, 21, 61, 29,
        36, 4, 44, 12, 52, 20, 60, 28,
        35, 3, 43, 11, 51, 19, 59, 27,
        34, 2, 42, 10, 50, 18, 58, 26,
        33, 1, 41, 9,  49, 17, 57, 25
    };

    public static readonly int[] E =
    {
        32, 1,  2,  3,  4,  5,
        4,  5,  6,  7,  8,  9,
        8,  9,  10, 11, 12, 13,
        12, 13, 14, 15, 16, 17,
        16, 17, 18, 19, 20, 21,
        20, 21, 22, 23, 24, 25,
        24, 25, 26, 27, 28, 29,
        28, 29, 30, 31, 32, 1
    };

    public static readonly int[] P =
    {
        16, 7,  20, 21, 29, 12, 28, 17,
        1,  15, 23, 26, 5,  18, 31, 10,
        2,  8,  24, 14, 32, 27, 3,  9,
        19, 13, 30, 6,  22, 11, 4,  25
    };

    public static readonly int[] PC1 =
    {
        57, 49, 41, 33, 25, 17, 9,
        1,  58, 50, 42, 34, 26, 18,
        10, 2,  59, 51, 43, 35, 27,
        19, 11, 3,  60, 52, 44, 36,
        63, 55, 47, 39, 31, 23, 15,
        7,  62, 54, 46, 38, 30, 22,
        14, 6,  61, 53, 45, 37, 29,
        21, 13, 5,  28, 20, 12, 4
    };

    public static readonly int[] PC2 =
    {
        14, 17, 11, 24, 1,  5,
        3,  28, 15, 6,  21, 10,
        23, 19, 12, 4,  26, 8,
        16, 7,  27, 20, 13, 2,
        41, 52, 31, 37, 47, 55,
        30, 40, 51, 45, 33, 48,
        44, 49, 39, 56, 34, 53,
        46, 42, 50, 36, 29, 32
    };

    public static readonly int[] Shifts =
    {
        1, 1, 2, 2, 2, 2, 2, 2, 1, 2, 2, 2, 2, 2, 2, 1
    };

    public static readonly int[][,] SBoxes = new int[8][,]
    {
        new int[,] {
            {14,4,13,1,2,15,11,8,3,10,6,12,5,9,0,7},
            {0,15,7,4,14,2,13,1,10,6,12,11,9,5,3,8},
            {4,1,14,8,13,6,2,11,15,12,9,7,3,10,5,0},
            {15,12,8,2,4,9,1,7,5,11,3,14,10,0,6,13}
        },
        new int[,] {
            {15,1,8,14,6,11,3,4,9,7,2,13,12,0,5,10},
            {3,13,4,7,15,2,8,14,12,0,1,10,6,9,11,5},
            {0,14,7,11,10,4,13,1,5,8,12,6,9,3,2,15},
            {13,8,10,1,3,15,4,2,11,6,7,12,0,5,14,9}
        },
        new int[,] {
            {10,0,9,14,6,3,15,5,1,13,12,7,11,4,2,8},
            {13,7,0,9,3,4,6,10,2,8,5,14,12,11,15,1},
            {13,6,4,9,8,15,3,0,11,1,2,12,5,10,14,7},
            {1,10,13,0,6,9,8,7,4,15,14,3,11,5,2,12}
        },
        new int[,] {
            {7,13,14,3,0,6,9,10,1,2,8,5,11,12,4,15},
            {13,8,11,5,6,15,0,3,4,7,2,12,1,10,14,9},
            {10,6,9,0,12,11,7,13,15,1,3,14,5,2,8,4},
            {3,15,0,6,10,1,13,8,9,4,5,11,12,7,2,14}
        },
        new int[,] {
            {2,12,4,1,7,10,11,6,8,5,3,15,13,0,14,9},
            {14,11,2,12,4,7,13,1,5,0,15,10,3,9,8,6},
            {4,2,1,11,10,13,7,8,15,9,12,5,6,3,0,14},
            {11,8,12,7,1,14,2,13,6,15,0,9,10,4,5,3}
        },
        new int[,] {
            {12,1,10,15,9,2,6,8,0,13,3,4,14,7,5,11},
            {10,15,4,2,7,12,9,5,6,1,13,14,0,11,3,8},
            {9,14,15,5,2,8,12,3,7,0,4,10,1,13,11,6},
            {4,3,2,12,9,5,15,10,11,14,1,7,6,0,8,13}
        },
        new int[,] {
            {4,11,2,14,15,0,8,13,3,12,9,7,5,10,6,1},
            {13,0,11,7,4,9,1,10,14,3,5,12,2,15,8,6},
            {1,4,11,13,12,3,7,14,10,15,6,8,0,5,9,2},
            {6,11,13,8,1,4,10,7,9,5,0,15,14,2,3,12}
        },
        new int[,] {
            {13,2,8,4,6,15,11,1,10,9,3,14,5,0,12,7},
            {1,15,13,8,10,3,7,4,12,5,6,11,0,14,9,2},
            {7,11,4,1,9,12,14,2,0,6,10,13,15,3,5,8},
            {2,1,14,7,4,10,8,13,15,12,9,0,3,5,6,11}
        }
    };
}

public class DesKeyExpansion : IKeyExpansion
{
    public byte[][] Expand(byte[] key)
    {
        if (key == null) throw new ArgumentNullException(nameof(key));
        if (key.Length != 8)
            throw new ArgumentException("Ключ DES должен быть 8 байт.", nameof(key));

        byte[] pc1 = PBoxStuff.PBox(key, DesTables.PC1, 1, BitOrder.FbFirst);

        uint c = ((uint)pc1[0] << 20) | ((uint)pc1[1] << 12) | ((uint)pc1[2] << 4) | (uint)(pc1[3] >> 4);
        uint d = ((uint)(pc1[3] & 0x0F) << 24) | ((uint)pc1[4] << 16) | ((uint)pc1[5] << 8) | pc1[6];

        c &= 0x0FFFFFFF;
        d &= 0x0FFFFFFF;

        byte[][] roundKeys = new byte[16][];

        for (int i = 0; i < 16; i++)
        {
            int shift = DesTables.Shifts[i];
            c = ((c << shift) | (c >> (28 - shift))) & 0x0FFFFFFF;
            d = ((d << shift) | (d >> (28 - shift))) & 0x0FFFFFFF;

            byte[] cd = new byte[7];
            cd[0] = (byte)((c >> 20) & 0xFF);
            cd[1] = (byte)((c >> 12) & 0xFF);
            cd[2] = (byte)((c >> 4) & 0xFF);
            cd[3] = (byte)(((c & 0x0F) << 4) | ((d >> 24) & 0x0F));
            cd[4] = (byte)((d >> 16) & 0xFF);
            cd[5] = (byte)((d >> 8) & 0xFF);
            cd[6] = (byte)(d & 0xFF);

            roundKeys[i] = PBoxStuff.PBox(cd, DesTables.PC2, 1, BitOrder.FbFirst);
        }

        return roundKeys;
    }
}

public class DesRoundFunction : IRoundEncryption
{
    public byte[] RoundEncription(byte[] data, byte[] key)
    {
        if (data == null) throw new ArgumentNullException(nameof(data));
        if (key == null) throw new ArgumentNullException(nameof(key));
        if (data.Length != 4)
            throw new ArgumentException("Правая половина блока DES должна быть 4 байта.", nameof(data));
        if (key.Length != 6)
            throw new ArgumentException("Раундовый ключ DES должен быть 6 байт.", nameof(key));

        byte[] expanded = PBoxStuff.PBox(data, DesTables.E, 1, BitOrder.FbFirst);

        byte[] xored = new byte[6];
        for (int i = 0; i < 6; i++)
            xored[i] = (byte)(expanded[i] ^ key[i]);

        byte[] sboxOut = new byte[4];
        for (int i = 0; i < 8; i++)
        {
            int bitOffset = i * 6;
            int byteIndex = bitOffset / 8;
            int bitInByte = bitOffset % 8;

            int sixBits;
            if (bitInByte <= 2)
            {
                sixBits = (xored[byteIndex] >> (2 - bitInByte)) & 0x3F;
            }
            else
            {
                int high = xored[byteIndex] & ((1 << (8 - bitInByte)) - 1);
                int lowBits = 6 - (8 - bitInByte);
                int low = (xored[byteIndex + 1] >> (8 - lowBits)) & ((1 << lowBits) - 1);
                sixBits = (high << lowBits) | low;
            }

            int row = ((sixBits & 0x20) >> 4) | (sixBits & 1);
            int col = (sixBits >> 1) & 0x0F;

            int sVal = DesTables.SBoxes[i][row, col];

            int outBitOffset = i * 4;
            int outByteIndex = outBitOffset / 8;
            int outBitInByte = outBitOffset % 8;

            if (outBitInByte == 0)
                sboxOut[outByteIndex] |= (byte)(sVal << 4);
            else
                sboxOut[outByteIndex] |= (byte)sVal;
        }

        return PBoxStuff.PBox(sboxOut, DesTables.P, 1, BitOrder.FbFirst);
    }
}

public class ReversedKeyExpansion : IKeyExpansion
{
    private readonly IKeyExpansion _inner;

    public ReversedKeyExpansion(IKeyExpansion inner)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    }

    public byte[][] Expand(byte[] key)
    {
        byte[][] keys = _inner.Expand(key);
        byte[][] reversed = new byte[keys.Length][];
        for (int i = 0; i < keys.Length; i++)
            reversed[i] = keys[keys.Length - 1 - i];
        return reversed;
    }
}

public class DesFeistel : FeistelNetwork, ISymmetricCode
{
    private byte[] _key;
    private readonly FeistelNetwork _decryptor;

    public DesFeistel()
        : base(new DesKeyExpansion(), new DesRoundFunction(), 16)
    {
        _decryptor = new FeistelNetwork(
            new ReversedKeyExpansion(new DesKeyExpansion()),
            new DesRoundFunction(),
            16);
    }

    public byte[] Key(byte[] key)
    {
        if (key == null || key.Length != 8)
            throw new ArgumentException("Ключ DES должен быть 8 байт.");
        _key = (byte[])key.Clone();
        return _key;
    }

    public byte[] Encription(byte[] data)
    {
        if (_key == null) throw new InvalidOperationException("Ключ не задан.");
        return EncryptDes(data, _key);
    }

    public byte[] Decription(byte[] data)
    {
        if (_key == null) throw new InvalidOperationException("Ключ не задан.");
        return DecryptDes(data, _key);
    }
    public byte[] EncryptDes(byte[] block, byte[] key)
    {
        if (block == null) throw new ArgumentNullException(nameof(block));
        if (key == null) throw new ArgumentNullException(nameof(key));
        if (block.Length != 8)
            throw new ArgumentException("Блок DES должен быть 8 байт.", nameof(block));
        if (key.Length != 8)
            throw new ArgumentException("Ключ DES должен быть 8 байт.", nameof(key));

        byte[] ip = PBoxStuff.PBox(block, DesTables.IP, 1, BitOrder.FbFirst);
        byte[] feistelOut = RoundEncription(ip, key);
        return PBoxStuff.PBox(feistelOut, DesTables.IP_Inv, 1, BitOrder.FbFirst);
    }

    public byte[] DecryptDes(byte[] block, byte[] key)
    {
        if (block == null) throw new ArgumentNullException(nameof(block));
        if (key == null) throw new ArgumentNullException(nameof(key));
        if (block.Length != 8)
            throw new ArgumentException("Блок DES должен быть 8 байт.", nameof(block));
        if (key.Length != 8)
            throw new ArgumentException("Ключ DES должен быть 8 байт.", nameof(key));

        byte[] ip = PBoxStuff.PBox(block, DesTables.IP, 1, BitOrder.FbFirst);
        byte[] feistelOut = _decryptor.RoundEncription(ip, key);
        return PBoxStuff.PBox(feistelOut, DesTables.IP_Inv, 1, BitOrder.FbFirst);
    }
}