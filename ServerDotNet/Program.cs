using System.Text.Json;
using System.Text.RegularExpressions;

// 1. Create the web app builder (sets up Kestrel web server, logging, config)
var builder = WebApplication.CreateBuilder(args);

// Read HOST and PORT from environment variables (defaults match the Node.js server)
string host = Environment.GetEnvironmentVariable("HOST") ?? "127.0.0.1";
int port = int.TryParse(Environment.GetEnvironmentVariable("PORT"), out int p) ? p : 3000;
builder.WebHost.UseUrls($"http://{host}:{port}");

// Allow cross-origin requests (CORS) - equivalent to Access-Control-Allow-* headers in server.js
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader());
});

// Build the app pipeline
var app = builder.Build();
app.UseCors();

// 2. Setup storage folder and validation rules
string dataDir = Path.Combine(AppContext.BaseDirectory, "data");
// When running with `dotnet run`, keep data next to Program.cs for easy inspection
if (Directory.Exists(Directory.GetCurrentDirectory()) &&
    File.Exists(Path.Combine(Directory.GetCurrentDirectory(), "ServerDotNet.csproj")))
{
    dataDir = Path.Combine(Directory.GetCurrentDirectory(), "data");
}
Directory.CreateDirectory(dataDir);

const int maxBodyBytes = 1024 * 1024; // 1 MB
var keyPattern = new Regex(@"^[a-zA-Z0-9_-]{1,64}$", RegexOptions.Compiled);
var prettyJsonOptions = new JsonSerializerOptions { WriteIndented = true };

string? GetFilePathForKey(string key)
{
    if (!keyPattern.IsMatch(key)) return null;

    string fullPath = Path.GetFullPath(Path.Combine(dataDir, $"{key}.json"));
    string basePath = Path.GetFullPath(dataDir) + Path.DirectorySeparatorChar;
    return fullPath.StartsWith(basePath, StringComparison.OrdinalIgnoreCase) ? fullPath : null;
}

// 3. Map HTTP endpoints (Minimal API style)

// GET /health
app.MapGet("/health", () => Results.Ok(new
{
    status = "ok",
    time = DateTime.UtcNow.ToString("O")
}));

// GET /json - list all stored keys
app.MapGet("/json", () =>
{
    var keys = Directory.GetFiles(dataDir, "*.json")
                        .Select(Path.GetFileNameWithoutExtension)
                        .OrderBy(k => k)
                        .ToArray();
    return Results.Ok(new { keys });
});

// GET /json/{key} - fetch one JSON file
app.MapGet("/json/{key}", async (string key) =>
{
    string? filePath = GetFilePathForKey(key);
    if (filePath is null)
        return Results.BadRequest(new { error = "Invalid key. Use 1-64 characters: letters, numbers, underscores, or hyphens." });

    if (!File.Exists(filePath))
        return Results.NotFound(new { error = $"No JSON found for key \"{key}\"." });

    string rawJson = await File.ReadAllTextAsync(filePath);
    return Results.Content(rawJson, "application/json; charset=utf-8");
});

// Shared handler for POST /json/{key} and PUT /json/{key}
async Task<IResult> SaveJsonHandler(string key, HttpRequest request)
{
    string? filePath = GetFilePathForKey(key);
    if (filePath is null)
        return Results.BadRequest(new { error = "Invalid key. Use 1-64 characters: letters, numbers, underscores, or hyphens." });

    if (request.ContentLength > maxBodyBytes)
        return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);

    using var reader = new StreamReader(request.Body);
    string rawBody = await reader.ReadToEndAsync();

    if (System.Text.Encoding.UTF8.GetByteCount(rawBody) > maxBodyBytes)
        return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);

    if (string.IsNullOrWhiteSpace(rawBody))
        return Results.BadRequest(new { error = "Request body is empty." });

    // Validate JSON by parsing it, then pretty-print it
    string formatted;
    try
    {
        using JsonDocument doc = JsonDocument.Parse(rawBody);
        formatted = JsonSerializer.Serialize(doc.RootElement, prettyJsonOptions);
    }
    catch (JsonException)
    {
        return Results.BadRequest(new { error = "Request body must be valid JSON." });
    }

    await File.WriteAllTextAsync(filePath, formatted);
    Console.WriteLine($"Saved \"{key}.json\" ({System.Text.Encoding.UTF8.GetByteCount(formatted)} bytes)");
    return Results.Ok(new { ok = true, key, file = $"{key}.json" });
}

app.MapPost("/json/{key}", SaveJsonHandler);
app.MapPut("/json/{key}", SaveJsonHandler);

// DELETE /json/{key} - delete one JSON file
app.MapDelete("/json/{key}", (string key) =>
{
    string? filePath = GetFilePathForKey(key);
    if (filePath is null)
        return Results.BadRequest(new { error = "Invalid key. Use 1-64 characters: letters, numbers, underscores, or hyphens." });

    if (!File.Exists(filePath))
        return Results.NotFound(new { error = $"No JSON found for key \"{key}\"." });

    File.Delete(filePath);
    Console.WriteLine($"Deleted \"{key}.json\"");
    return Results.Ok(new { ok = true, key });
});

Console.WriteLine($"JSON Server (.NET) running at http://{host}:{port}");
Console.WriteLine($"Data directory: {dataDir}");

app.Run();
