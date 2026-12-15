using Coursework.Ciphers;

namespace Coursework.Client;

internal sealed class LabCipherAdapter(CipherId id) : ISymmetricCode
{
    private ISymmetricCipher cipher = null!;

    public int BlockSize => cipher.BlockSize;

    public byte[] Key(byte[] key)
    {
        cipher = id switch
        {
            CipherId.Magenta => new Magenta(key),
            CipherId.Mars => new Mars(key),
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
        return key;
    }

    public byte[] Encription(byte[] data)
    {
        byte[] result = new byte[BlockSize];
        cipher.EncryptBlock(data, result);
        return result;
    }

    public byte[] Decription(byte[] data)
    {
        byte[] result = new byte[BlockSize];
        cipher.DecryptBlock(data, result);
        return result;
    }
}
