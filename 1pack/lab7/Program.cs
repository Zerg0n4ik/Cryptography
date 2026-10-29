using System.Security.Cryptography;

namespace Lab7;

internal static class Program
{
    private static async Task<int> Main()
    {
        string folder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", ".."));
        string imagePath = Path.GetFullPath(Path.Combine(folder, "..", "lab5", "i.webp"));

        byte[] data = RandomNumberGenerator.GetBytes(1024);
        byte[] image = await File.ReadAllBytesAsync(imagePath);
        byte[] key = RandomNumberGenerator.GetBytes(16);
        byte[] iv = RandomNumberGenerator.GetBytes(16);
        object[] extraParams = { RandomNumberGenerator.GetBytes(16) };
        bool success = true;

        foreach (EncryptMode mode in Enum.GetValues<EncryptMode>())
        {
            var cipher = new EncryptionAlgoritm(new DealCipher(), key, mode, StuffingMode.PKCS7, iv, extraParams);

            byte[] encrypted = await cipher.EncryptAsync(data);
            byte[] decrypted = await cipher.DecryptAsync(encrypted);
            bool dataOk = data.AsSpan().SequenceEqual(decrypted);

            byte[] encryptedImage = await cipher.EncryptAsync(image);
            byte[] restored = await cipher.DecryptAsync(encryptedImage);
            bool imageOk = image.AsSpan().SequenceEqual(restored);

            Console.WriteLine($"{mode}: байты {(dataOk ? "OK" : "FAIL")}, картинка {(imageOk ? "OK" : "FAIL")}");
            success &= dataOk && imageOk;
        }

        return success ? 0 : 1;
    }
}
