# JSON Server (.NET / C#)

A learning mirror of `Server/server.js` written with ASP.NET Core Minimal APIs (`.NET 10`, zero external NuGet packages).

Unity's `JsonServerClient.cs` works with **either** server without changing a single line of Unity code, because both expose the exact same HTTP endpoints on `http://127.0.0.1:3000`.

## Run the .NET server

```powershell
cd "I:\Education\Works\Unity\SpaceShooter_New\ServerDotNet"
dotnet run
```

*(Make sure the Node.js server isn't already using port `3000`, or run with a different port: `$env:PORT = 3001; dotnet run`.)*

## How .NET / C# maps to Node.js

| Concept | Node.js (`Server/server.js`) | .NET / C# (`ServerDotNet/Program.cs`) |
| --- | --- | --- |
| Built-in web server | `http.createServer(...)` | `WebApplication.CreateBuilder(args)` (Kestrel) |
| Routing | Manual `if` + regex matching on `req.url` | `app.MapGet`, `app.MapPost`, `app.MapPut`, `app.MapDelete` |
| Route parameter | Regex capture group `match[1]` | `"/json/{key}"` passed directly as `string key` |
| JSON parsing | `JSON.parse()` / `JSON.stringify()` | `JsonDocument.Parse()` / `JsonSerializer.Serialize()` |
| CORS | Manually setting `Access-Control-*` headers | `builder.Services.AddCors(...)` + `app.UseCors()` |
| File I/O | `fs.readFileSync` / `fs.writeFileSync` | `await File.ReadAllTextAsync` / `await File.WriteAllTextAsync` |
| Execution model | Interpreted (`node server.js`) | Compiled then run (`dotnet run` or `dotnet build`) |
| Project config | `package.json` | `ServerDotNet.csproj` |

## Bonus for Unity devs
In Node.js, you duplicate data shapes in JavaScript. In .NET, you can share C# classes (like `PlayerSaveData`) directly between Unity and your server if you want typed models instead of raw JSON strings.
