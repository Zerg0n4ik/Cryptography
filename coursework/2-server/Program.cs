using Coursework.Server;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Cryptography;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://127.0.0.1:5182").PreferHostingUrls(true);

builder.Services.AddMemoryCache();
string dataRoot = builder.Configuration["data-root"] ?? Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CryptographyCoursework");
var accounts = new AccountStore(dataRoot);
var files = new FileStore(dataRoot);

var app = builder.Build();
app.UseExceptionHandler(errorApp => errorApp.Run(context => Results.Problem().ExecuteAsync(context)));

app.MapPost("/api/register", async (Credentials credentials, CancellationToken cancellationToken) =>
{
    if (!AccountStore.TryNormalize(credentials, out string login, out string password))
        return Results.BadRequest(new { message = "Логин: от 1 до 64 латинских букв, цифр, дефисов или подчёркиваний. Пароль: от 1 до 256 символов." });

    return await accounts.RegisterAsync(login, password, cancellationToken)
        ? Results.StatusCode(StatusCodes.Status201Created)
        : Results.Conflict(new { message = "Логин уже занят." });
});

app.MapPost("/api/login", async (Credentials credentials, IMemoryCache sessions, CancellationToken cancellationToken) =>
{
    if (!AccountStore.TryNormalize(credentials, out string login, out string password)
        || !await accounts.VerifyAsync(login, password, cancellationToken))
        return Results.Unauthorized();

    string token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    var lifetime = TimeSpan.FromHours(1);
    sessions.Set(token, login, lifetime);
    return Results.Ok(new { token, expiresInSeconds = (int)lifetime.TotalSeconds });
});

var fileApi = app.MapGroup("/api/files");
const string LoginItem = "AccountLogin";
fileApi.AddEndpointFilter(async (invocation, next) =>
{
    HttpContext context = invocation.HttpContext;
    string authorization = context.Request.Headers.Authorization.ToString();
    var sessions = context.RequestServices.GetRequiredService<IMemoryCache>();
    if (authorization.Length != 71 || !authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
        || !sessions.TryGetValue(authorization[7..], out string? login))
        return Results.Unauthorized();

    context.Items[LoginItem] = login;
    return await next(invocation);
});

fileApi.MapGet("", (HttpContext context) => Results.Ok(files.List(Login(context))));

fileApi.MapPut("", async (string? path, HttpContext context, CancellationToken cancellationToken) =>
{
    if (!FileStore.TryGetName(path, out string name))
        return InvalidPath();

    return await files.StoreAsync(Login(context), name, context.Request.Body, cancellationToken)
        ? Results.StatusCode(StatusCodes.Status201Created)
        : Results.Conflict(new { message = "Файл с таким именем уже существует." });
});

fileApi.MapGet("/content", (string? path, HttpContext context) =>
{
    if (!FileStore.TryGetName(path, out string name))
        return InvalidPath();

    var stream = files.Open(Login(context), name);
    return stream is null ? Results.NotFound() : Results.File(stream, "application/octet-stream");
});

fileApi.MapDelete("", (string? path, HttpContext context) =>
{
    if (!FileStore.TryGetName(path, out string name))
        return InvalidPath();

    return files.Delete(Login(context), name) ? Results.NoContent() : Results.NotFound();
});

await app.RunAsync();

static string Login(HttpContext context) => (string)context.Items[LoginItem]!;

static IResult InvalidPath() => Results.BadRequest(new { message = "Укажите путь вида /имя-файла." });
