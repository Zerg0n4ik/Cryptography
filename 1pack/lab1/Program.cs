using System;

public enum BitOrder
{
    FbFirst,
    LbFirst
}

static class PBoxStuff
{
    static public int GetBit(byte[] value, int index, BitOrder bitOrder, int startIndex)
    {
        int zeroBased = index - startIndex;
        int byteIndex = zeroBased / 8;
        int bitInByte = zeroBased % 8;
        int bitPos = (bitOrder == BitOrder.FbFirst) ? (7 - bitInByte) : bitInByte;
        return (value[byteIndex] >> bitPos) & 1;
    }

    static public byte[] PBox(byte[] x, int[] P, int startIndex, BitOrder bitOrder)
    {
        int m = P.Length;
        int outputBytes = (m + 7) / 8;
        byte[] y = new byte[outputBytes];

        for (int k = 0; k < m; k++)
        {
            int bit = GetBit(x, P[k], bitOrder, startIndex);
            int byteIndex = k / 8;
            int bitInByte = k % 8;
            int bitPos = 7 - bitInByte;

            if (bit == 1)
                y[byteIndex] |= (byte)(1 << bitPos);
        }

        return y;
    }
}
