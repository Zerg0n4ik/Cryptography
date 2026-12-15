namespace Coursework.Server;

internal sealed class FileStore(string dataRoot)
{
    private readonly string filesRoot = Directory.CreateDirectory(Path.Combine(dataRoot, "files")).FullName;

    public static bool TryGetName(string? path, out string name)
    {
        name = path is { Length: > 1 } && path[0] == '/' ? path[1..] : "";
        if (name.Length is < 1 or > 255 || name.EndsWith('.') || name.EndsWith(' ')
            || name.Any(ch => char.IsControl(ch) || "<>:\"/\\|?*".Contains(ch))
            || System.Text.Encoding.UTF8.GetByteCount(name) > 255)
            return false;

        string stem = name.Split('.', 2)[0].TrimEnd().ToUpperInvariant();
        return stem is not ("CON" or "PRN" or "AUX" or "NUL" or "CONIN$" or "CONOUT$")
            && !(stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal))
                && "0123456789¹²³".Contains(stem[3]));
    }

    public IEnumerable<StoredFile> List(string login)
    {
        var directory = new DirectoryInfo(UserDirectory(login));
        return directory.Exists
            ? directory.EnumerateFiles().OrderBy(file => file.Name, StringComparer.Ordinal)
                .Select(file => new StoredFile("/" + file.Name, file.Length))
            : [];
    }

    public async Task<bool> StoreAsync(string login, string name, Stream content, CancellationToken cancellationToken)
    {
        string directory = UserDirectory(login);
        Directory.CreateDirectory(directory);
        string staging = Directory.CreateDirectory(Path.Combine(AccountDirectory(login), "pending")).FullName;
        string pending = Path.Combine(staging, Guid.NewGuid().ToString("N"));
        string destination = Path.Combine(directory, name);
        try
        {
            await using (var file = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, useAsync: true))
                await content.CopyToAsync(file, cancellationToken);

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

    public FileStream? Open(string login, string name)
    {
        try
        {
            return new FileStream(Path.Combine(UserDirectory(login), name), FileMode.Open, FileAccess.Read,
                FileShare.Read | FileShare.Delete, 65536, useAsync: true);
        }
        catch (IOException ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    public bool Delete(string login, string name)
    {
        string path = Path.Combine(UserDirectory(login), name);
        if (!File.Exists(path))
            return false;

        File.Delete(path);
        return true;
    }

    private string AccountDirectory(string login) => Path.Combine(filesRoot, $"account-{login}");
    private string UserDirectory(string login) => Path.Combine(AccountDirectory(login), "data");
}

internal sealed record StoredFile(string Path, long SizeBytes);
