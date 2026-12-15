using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Coursework.Client;

internal enum CipherId : byte
{
    Magenta = 1,
    Mars = 2
}

internal static class FileEncryption
{
    private const int LegacyHeaderSize = 29;
    private const int HeaderSize = LegacyHeaderSize + 1;
    private const int ChunkSize = 64 * 1024;
    private const int BlockSize = 16;
    private const int TagSize = 32;
    private const string IntegrityError = "Неверный ключ или файл повреждён.";

    public static bool IsValidKeySize(CipherId id, int length) => id switch
    {
        CipherId.Magenta => length is 16 or 24 or 32,
        CipherId.Mars => length is >= 16 and <= 56 && length % 4 == 0,
        _ => false
    };

    public static async Task EncryptAsync(Stream input, Stream output, CipherId id, EncryptMode mode, byte[] key)
    {
        byte[] header = new byte[HeaderSize];
        "CRF2"u8.CopyTo(header);
        header[4] = (byte)id;
        RandomNumberGenerator.Fill(header.AsSpan(5, 16));
        long length = input.Length - input.Position;
        BinaryPrimitives.WriteInt64BigEndian(header.AsSpan(21), length);
        header[^1] = (byte)mode;
        await output.WriteAsync(header);
        await TransformAsync(input, output, id, mode, key, header, length, decrypt: false);
    }

    public static async Task DecryptAsync(Stream input, Stream output, CipherId id, EncryptMode mode, byte[] key)
    {
        byte[] header = new byte[HeaderSize];
        await input.ReadExactlyAsync(header.AsMemory(0, LegacyHeaderSize));
        bool legacy = header.AsSpan(0, 4).SequenceEqual("CRF1"u8);
        if (!legacy && !header.AsSpan(0, 4).SequenceEqual("CRF2"u8))
            throw new InvalidDataException("Неизвестный формат файла.");
        if (header[4] != (byte)id)
            throw new InvalidDataException("Выбранный алгоритм не совпадает с алгоритмом файла.");

        if (!legacy)
            await input.ReadExactlyAsync(header.AsMemory(LegacyHeaderSize));
        EncryptMode storedMode = legacy ? EncryptMode.CTR : (EncryptMode)header[^1];
        if (!Enum.IsDefined(storedMode))
            throw new InvalidDataException("Неизвестный режим шифрования файла.");
        if (storedMode != mode)
            throw new InvalidDataException($"Для этого файла выберите режим {storedMode}.");

        long length = BinaryPrimitives.ReadInt64BigEndian(header.AsSpan(21));
        if (length < 0)
            throw new InvalidDataException("Некорректный размер зашифрованного файла.");

        await TransformAsync(input, output, id, mode, key, legacy ? header[..LegacyHeaderSize] : header, length, decrypt: true);
        if (await input.ReadAsync(new byte[1]) != 0)
            throw new CryptographicException(IntegrityError);
    }

    private static async Task TransformAsync(Stream input, Stream output, CipherId id, EncryptMode mode,
        byte[] key, byte[] header, long length, bool decrypt)
    {
        bool legacy = header.Length == LegacyHeaderSize;
        byte[] salt = header[5..21];
        byte[] encryptionKey = new byte[key.Length];
        byte[] macKey = new byte[TagSize];
        try
        {
            HKDF.DeriveKey(HashAlgorithmName.SHA256, key, encryptionKey, salt,
                legacy ? "CRF1 encryption"u8 : "CRF2 encryption"u8);
            HKDF.DeriveKey(HashAlgorithmName.SHA256, key, macKey, salt,
                legacy ? "CRF1 authentication"u8 : "CRF2 authentication"u8);
            using var mac = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256, macKey);
            if (legacy)
            {
                mac.AppendData(header);
                await DecryptLegacyAsync(input, output, id, encryptionKey, mac, length);
                return;
            }

            byte[] index = new byte[8];
            long chunk = 0;
            do
            {
                int count = (int)Math.Min(length, ChunkSize);
                BinaryPrimitives.WriteInt64BigEndian(index, chunk++);
                byte[] parameters = HKDF.DeriveKey(HashAlgorithmName.SHA256, key, 2 * BlockSize, salt, index);
                byte[] iv = parameters[..BlockSize];
                if (mode == EncryptMode.RandomDelta)
                    iv[^1] |= 1;

                var algorithm = new EncryptionAlgoritm(new LabCipherAdapter(id), encryptionKey,
                    mode, StuffingMode.PKCS7, iv, parameters[BlockSize..]);
                mac.AppendData(header);
                mac.AppendData(index);
                if (decrypt)
                    await DecryptChunkAsync(input, output, algorithm, mac, count);
                else
                    await EncryptChunkAsync(input, output, algorithm, mac, count);
                length -= count;
            } while (length > 0);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(encryptionKey);
            CryptographicOperations.ZeroMemory(macKey);
        }
    }

    private static async Task EncryptChunkAsync(Stream input, Stream output, EncryptionAlgoritm algorithm,
        IncrementalHash mac, int count)
    {
        byte[] plaintext = new byte[count];
        try
        {
            await input.ReadExactlyAsync(plaintext);
            byte[] ciphertext = await algorithm.EncryptAsync(plaintext);
            mac.AppendData(ciphertext);
            await output.WriteAsync(ciphertext);
            await output.WriteAsync(mac.GetHashAndReset());
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    private static async Task DecryptChunkAsync(Stream input, Stream output, EncryptionAlgoritm algorithm,
        IncrementalHash mac, int count)
    {
        int paddedSize = count + BlockSize - count % BlockSize;
        byte[] ciphertext = new byte[paddedSize];
        await input.ReadExactlyAsync(ciphertext);
        mac.AppendData(ciphertext);
        await VerifyTagAsync(input, mac);
        byte[] plaintext = await algorithm.DecryptAsync(ciphertext);
        try
        {
            if (plaintext.Length != count)
                throw new CryptographicException(IntegrityError);
            await output.WriteAsync(plaintext);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    private static async Task VerifyTagAsync(Stream input, IncrementalHash mac)
    {
        byte[] tag = new byte[TagSize];
        await input.ReadExactlyAsync(tag);
        if (!CryptographicOperations.FixedTimeEquals(mac.GetHashAndReset(), tag))
            throw new CryptographicException(IntegrityError);
    }

    private static async Task DecryptLegacyAsync(Stream input, Stream output, CipherId id, byte[] encryptionKey,
        IncrementalHash mac, long length)
    {
        for (long offset = 0; offset < length;)
        {
            int count = (int)Math.Min(length - offset, ChunkSize);
            byte[] ciphertext = new byte[count];
            await input.ReadExactlyAsync(ciphertext);
            mac.AppendData(ciphertext);
            byte[] iv = new byte[BlockSize];
            BinaryPrimitives.WriteInt64BigEndian(iv.AsSpan(8), offset / BlockSize);
            var algorithm = new EncryptionAlgoritm(new LabCipherAdapter(id), encryptionKey,
                EncryptMode.CTR, StuffingMode.Zeros, iv);
            byte[] plaintext = await algorithm.EncryptAsync(ciphertext);
            try
            {
                await output.WriteAsync(plaintext.AsMemory(0, count));
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plaintext);
            }
            offset += count;
        }
        await VerifyTagAsync(input, mac);
    }
}
