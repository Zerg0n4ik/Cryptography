using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Coursework.Client;

internal sealed class StorageClient(HttpClient http)
{
    private string? token;
    public bool IsSignedIn => token is not null;

    public void SignOut() => token = null;

    public async Task RegisterAsync(string login, string password)
    {
        using var response = await http.PostAsJsonAsync("/api/register", new { login, password });
        CheckStatus(response);
    }

    public async Task LoginAsync(string login, string password)
    {
        using var response = await http.PostAsJsonAsync("/api/login", new { login, password });
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            throw new InvalidOperationException("Неверный логин или пароль.");
        CheckStatus(response);
        var session = await response.Content.ReadFromJsonAsync<Session>();
        token = session?.Token ?? throw new InvalidDataException("Сервер не вернул токен входа.");
    }

    public async Task<StoredFile[]> ListAsync()
    {
        using var request = Request(HttpMethod.Get, "/api/files");
        using var response = await http.SendAsync(request);
        CheckStatus(response);
        return await response.Content.ReadFromJsonAsync<StoredFile[]>() ?? [];
    }

    public async Task UploadAsync(string source, string remote, CipherId algorithm, EncryptMode mode, byte[] key)
    {
        await using var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, useAsync: true);
        string temporary = Path.Combine(Path.GetTempPath(), $"cryptography-{Guid.NewGuid():N}.tmp");
        await using var encrypted = new FileStream(temporary, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None,
            65536, FileOptions.Asynchronous | FileOptions.DeleteOnClose);
        await FileEncryption.EncryptAsync(input, encrypted, algorithm, mode, key);
        encrypted.Position = 0;

        using var request = Request(HttpMethod.Put, FileRoute("/api/files", remote));
        request.Content = new StreamContent(encrypted);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        using var response = await http.SendAsync(request);
        CheckStatus(response);
    }

    public async Task DownloadAsync(string remote, string destination, CipherId algorithm, EncryptMode mode, byte[] key)
    {
        destination = Path.GetFullPath(destination);
        if (File.Exists(destination) || Directory.Exists(destination))
            throw new IOException("Путь сохранения уже занят.");

        using var request = Request(HttpMethod.Get, FileRoute("/api/files/content", remote));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        CheckStatus(response);
        await using var input = await response.Content.ReadAsStreamAsync();

        string pending = Path.Combine(Path.GetDirectoryName(destination)!, $".cryptography-{Guid.NewGuid():N}.tmp");
        try
        {
            await using (var output = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, useAsync: true))
                await FileEncryption.DecryptAsync(input, output, algorithm, mode, key);
            File.Move(pending, destination);
        }
        catch (EndOfStreamException ex)
        {
            throw new InvalidDataException("Зашифрованный файл получен не полностью.", ex);
        }
        finally
        {
            File.Delete(pending);
        }
    }

    public async Task DeleteAsync(string remote)
    {
        using var request = Request(HttpMethod.Delete, FileRoute("/api/files", remote));
        using var response = await http.SendAsync(request);
        CheckStatus(response);
    }

    private HttpRequestMessage Request(HttpMethod method, string route) => new(method, route)
    {
        Headers = { Authorization = new AuthenticationHeaderValue("Bearer", token) }
    };

    private void CheckStatus(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
            return;

        if (response.StatusCode == HttpStatusCode.Unauthorized)
            token = null;
        string message = response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Срок действия сеанса истёк. Выполните вход снова.",
            HttpStatusCode.NotFound => "Файл не найден.",
            HttpStatusCode.Conflict => "Логин или имя файла уже заняты.",
            HttpStatusCode.BadRequest => "Проверьте параметры запроса, логин, пароль или путь файла.",
            HttpStatusCode.RequestEntityTooLarge => "Файл превышает ограничение размера на сервере.",
            _ => $"Сервер ответил кодом {(int)response.StatusCode}."
        };
        throw new HttpRequestException(message, null, response.StatusCode);
    }

    private static string FileRoute(string route, string path) => $"{route}?path={Uri.EscapeDataString(path)}";

    private sealed record Session(string Token);
}

internal sealed record StoredFile(string Path, long SizeBytes);
