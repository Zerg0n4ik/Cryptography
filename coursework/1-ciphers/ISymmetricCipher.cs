namespace Coursework.Ciphers;

public interface ISymmetricCipher
{
    int BlockSize { get; }
    void EncryptBlock(ReadOnlySpan<byte> plaintext, Span<byte> ciphertext);
    void DecryptBlock(ReadOnlySpan<byte> ciphertext, Span<byte> plaintext);
}
