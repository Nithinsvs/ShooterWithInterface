# JSON Server for Unity

A lightweight Node.js server (zero extra dependencies) for storing and fetching JSON files by key/ID from Unity.

Files are saved under `Server/data/<key>.json`.

## Start the server

```powershell
cd Server
node server.js
```

Or with a custom port/host:

```powershell
$env:PORT = 8080
$env:HOST = "0.0.0.0" # allow LAN devices to connect
node server.js
```

Default URL: `http://127.0.0.1:3000`

## Endpoints

| Method | Path | Description |
| --- | --- | --- |
| `GET` | `/health` | Check server status |
| `GET` | `/json` | List all stored keys |
| `GET` | `/json/:key` | Fetch JSON for `key` |
| `POST` / `PUT` | `/json/:key` | Save/overwrite JSON for `key` |
| `DELETE` | `/json/:key` | Delete JSON for `key` |

Keys must be 1–64 characters matching `a-z`, `A-Z`, `0-9`, `_`, or `-`.

## Quick test (PowerShell)

```powershell
# Health check
Invoke-RestMethod http://127.0.0.1:3000/health

# Send JSON
Invoke-RestMethod -Method Post -Uri http://127.0.0.1:3000/json/player1 -ContentType "application/json" -Body '{"score":120,"health":100,"currencyAmount":50}'

# Fetch JSON
Invoke-RestMethod http://127.0.0.1:3000/json/player1

# List all keys
Invoke-RestMethod http://127.0.0.1:3000/json
```
