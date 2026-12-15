using System.Security.Cryptography;
using System.Text.Json;

namespace Coursework.Server;

internal sealed record Credentials(string? Login, string? Password);

internal sealed class AccountStore(string dataRoot)
{
    private const int Iterations = 600_000;
    private static readonly byte[] EmptySalt = new byte[16];
    private readonly string directory = Directory.CreateDirectory(Path.Combine(dataRoot, "accounts")).FullName;

    public static bool TryNormalize(Credentials credentials, out string login, out string password)
    {
        login = (credentials.Login ?? "").ToLowerInvariant();
        password = credentials.Password ?? "";
        return login.Length is >= 1 and <= 64 && password.Length is >= 1 and <= 256
            && login.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '-' or '_');
    }

    public async Task<bool> RegisterAsync(string login, string password, CancellationToken cancellationToken)
    {
        string destination = AccountPath(login);
        if (File.Exists(destination))
            return false;

        byte[] salt = RandomNumberGenerator.GetBytes(16);
        var account = new PasswordHash(salt, DeriveHash(password, salt, Iterations), Iterations);
        string pending = Path.Combine(directory, $"{Guid.NewGuid():N}.tmp");
        try
        {
            await using (var file = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, useAsync: true))
                await JsonSerializer.SerializeAsync(file, account, cancellationToken: cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(pending, destination);
            return true;
        }
        catch (IOException) when (File.Exists(destination))
        {
            return false;
        }
        finally
        {
            File.Delete(pending);
        }
    }

    public async Task<bool> VerifyAsync(string login, string password, CancellationToken cancellationToken)
    {
        string path = AccountPath(login);
        PasswordHash? account = null;
        try
        {
            await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
            account = await JsonSerializer.DeserializeAsync<PasswordHash>(file, cancellationToken: cancellationToken);
        }
        catch (FileNotFoundException)
        {
        }

        byte[] candidate = DeriveHash(password, account?.Salt ?? EmptySalt, account?.Iterations ?? Iterations);
        return account is not null && CryptographicOperations.FixedTimeEquals(candidate, account.Hash);
    }

    private string AccountPath(string login) => Path.Combine(directory, $"account-{login}.json");

    private static byte[] DeriveHash(string password, byte[] salt, int iterations) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32);

    private sealed record PasswordHash(byte[] Salt, byte[] Hash, int Iterations);
}
