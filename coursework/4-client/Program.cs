using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Coursework.Client;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = Encoding.UTF8;

var server = new Uri("http://127.0.0.1:5182");
using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { BaseAddress = server };
var client = new StorageClient(http);
Console.WriteLine($"Хранилище файлов — {server}");

while (true)
{
    Console.WriteLine(client.IsSignedIn
        ? "\n3. Список файлов  4. Загрузить   5. Скачать    6. Удалить\n7. Выйти из аккаунта\n0. Закрыть программу"
        : "\n1. Регистрация    2. Вход\n0. Закрыть программу");
    Console.Write("Действие: ");
    string? choice = Console.ReadLine()?.Trim();
    if (choice is null or "0")
        return 0;

    try
    {
        if (!client.IsSignedIn)
        {
            if (choice is not ("1" or "2"))
            {
                Console.WriteLine(choice is "3" or "4" or "5" or "6"
                    ? "Сначала выполните вход."
                    : "Выберите действие из меню.");
                continue;
            }

            string login = ReadRequired("Логин");
            string password = ReadSecret("Пароль");
            if (choice == "1")
            {
                await client.RegisterAsync(login, password);
                Console.WriteLine("Пользователь зарегистрирован. Выполните вход.");
            }
            else
            {
                await client.LoginAsync(login, password);
                Console.WriteLine($"Выполнен вход: {login}.");
            }
            continue;
        }

        switch (choice)
        {
            case "1":
            case "2":
                Console.WriteLine("Сначала выйдите из текущего аккаунта.");
                break;
            case "3":
                var files = await client.ListAsync();
                if (files.Length == 0)
                    Console.WriteLine("Хранилище пусто.");
                foreach (var file in files)
                    Console.WriteLine($"{file.Path}\t{file.SizeBytes} байт");
                break;
            case "4":
                string source = ReadRequired("Путь к локальному файлу");
                string fallback = "/" + Path.GetFileName(source);
                Console.Write($"Путь на сервере [{fallback}]: ");
                string? remote = Console.ReadLine()?.Trim();
                if (remote is null)
                    return 0;
                await WithKeyAsync((id, mode, key) => client.UploadAsync(source, NormalizeRemote(remote.Length == 0 ? fallback : remote), id, mode, key));
                Console.WriteLine("Файл зашифрован и загружен.");
                break;
            case "5":
                string downloadPath = NormalizeRemote(ReadRequired("Путь файла на сервере"));
                string destination = ReadRequired("Куда сохранить расшифрованный файл");
                await WithKeyAsync((id, mode, key) => client.DownloadAsync(downloadPath, destination, id, mode, key));
                Console.WriteLine("Файл скачан и расшифрован.");
                break;
            case "6":
                await client.DeleteAsync(NormalizeRemote(ReadRequired("Путь файла на сервере")));
                Console.WriteLine("Файл удалён.");
                break;
            case "7":
                client.SignOut();
                Console.WriteLine("Вы вышли из аккаунта.");
                break;
            default:
                Console.WriteLine("Выберите действие из меню.");
                break;
        }
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or HttpRequestException
        or CryptographicException or JsonException or ArgumentException or InvalidOperationException
        or OperationCanceledException or NotSupportedException or InvalidDataException)
    {
        Console.WriteLine($"Ошибка. {ex.Message}");
    }
}

static string NormalizeRemote(string path) => path.StartsWith('/') ? path : "/" + path;

static string ReadRequired(string label)
{
    Console.Write($"{label}: ");
    string? value = Console.ReadLine()?.Trim();
    return string.IsNullOrEmpty(value) ? throw new ArgumentException($"Заполните поле «{label}».") : value;
}

static string ReadSecret(string label)
{
    Console.Write($"{label}: ");
    if (Console.IsInputRedirected)
        return Console.ReadLine() ?? "";

    var secret = new StringBuilder();
    while (true)
    {
        var key = Console.ReadKey(intercept: true);
        if (key.Key == ConsoleKey.Enter)
        {
            Console.WriteLine();
            return secret.ToString();
        }
        if (key.Key == ConsoleKey.Backspace && secret.Length > 0)
        {
            secret.Length--;
            Console.Write("\b \b");
        }
        else if (!char.IsControl(key.KeyChar))
        {
            secret.Append(key.KeyChar);
            Console.Write('*');
        }
    }
}

static EncryptMode ReadMode()
{
    var modes = Enum.GetValues<EncryptMode>();
    Console.WriteLine("Доступные режимы шифрования");
    Console.WriteLine(string.Join("  ", modes.Select((mode, index) => $"{index + 1}. {mode}")));
    if (!int.TryParse(ReadRequired("Режим шифрования"), out int choice) || choice < 1 || choice > modes.Length)
        throw new ArgumentException($"Выберите режим от 1 до {modes.Length}.");
    return modes[choice - 1];
}

static async Task WithKeyAsync(Func<CipherId, EncryptMode, byte[], Task> operation)
{
    var id = ReadRequired("Алгоритм (1 — MAGENTA, 2 — MARS)") switch
    {
        "1" => CipherId.Magenta,
        "2" => CipherId.Mars,
        _ => throw new ArgumentException("Выберите алгоритм 1 или 2.")
    };
    EncryptMode mode = ReadMode();
    string keyLabel = id == CipherId.Magenta ? "Ключ HEX (32, 48 или 64 цифры)"
        : "Ключ HEX (32–112 цифр, длина кратна 8)";
    string hex = ReadSecret(keyLabel).Trim();
    if (!FileEncryption.IsValidKeySize(id, hex.Length / 2) || hex.Length % 2 != 0 || !hex.All(Uri.IsHexDigit))
        throw new ArgumentException("Введите ключ нужной длины в шестнадцатеричном виде.");

    byte[] key = Convert.FromHexString(hex);
    try
    {
        await operation(id, mode, key);
    }
    finally
    {
        CryptographicOperations.ZeroMemory(key);
    }
}
