using System.Security.Cryptography;

namespace Lab5;

internal static class Program
{
    private static async Task<int> Main()
    {
        string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", ".."));
        string folder = Path.Combine(root, "1pack", "lab5");
        string imagePath = Path.Combine(folder, "i.webp");

        byte[] data = RandomNumberGenerator.GetBytes(1024);
        byte[] image = await File.ReadAllBytesAsync(imagePath);
        byte[] key = RandomNumberGenerator.GetBytes(8);
        byte[] iv = RandomNumberGenerator.GetBytes(8);
        object[] extraParams = { RandomNumberGenerator.GetBytes(8) };
        bool success = true;

        foreach (EncryptMode mode in Enum.GetValues<EncryptMode>())
        {
            var cipher = new EncryptionAlgoritm(new DesFeistel(), key, mode, StuffingMode.PKCS7, iv, extraParams);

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