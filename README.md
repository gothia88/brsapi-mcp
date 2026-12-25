# BrsApi MCP Server

A C#/.NET [Model Context Protocol](https://modelcontextprotocol.io/) server that exposes [BrsApi.ir](https://brsapi.ir/) Iranian market-data endpoints as agent tools.

It supports two transports from the same binary:

- **stdio** — for local MCP clients (OpenCode, Claude Desktop, VS Code agents).
- **Streamable HTTP** — for publishing/remote use (`POST /mcp`).

## Features

- 16 typed tools covering TSETMC (Bourse), Codal, IME (Kala exchange), and global commodities.
- Per-request API key support in HTTP mode via `X-BrsApi-Key` header (never embed a shared key in a public server).
- Input validation for symbols, type ranges, and Jalali dates.
- Response caching (memory + disk) to protect small daily quotas.
- Per-key request pacing (default 300 ms minimum interval) to respect BrsApi fair-use rules.
- Browser `User-Agent` and UTF-8 handling.

## Requirements

- .NET 8 SDK (or .NET 10 SDK with compatible target changes)
- A BrsApi API key from <https://brsapi.ir/tsetmc-exchange-free-bourse-api-key-request/>

## Build & run

```powershell
cd D:\brsapi-mcp
dotnet build
```

### Local stdio mode

Set the key in the environment, then let your MCP client launch the server:

```powershell
$env:BRSAPI_KEY = "YOUR_BRSAPI_KEY"
dotnet run --project .\BrsApiMcp.csproj
```

### HTTP mode

```powershell
$env:PORT = "5099"
dotnet run --project .\BrsApiMcp.csproj -- --http
```

Endpoints:

- Health: `GET http://localhost:5099/health`
- MCP: `POST http://localhost:5099/mcp`
- Index page: `GET http://localhost:5099/`

In HTTP mode, send the BrsApi key per request:

```
X-BrsApi-Key: YOUR_BRSAPI_KEY
```

Also accepted: `X-Api-Key: <key>` or `Authorization: Bearer <key>`.

> **Important:** BrsApi keys are personal and transferring/sharing a key or reselling the API is against BrsApi rules. For a public deployment, do **not** set `BRSAPI_KEY` on the server; require each caller to pass their own key header. Consider adding your own authentication in front of `/mcp` as well.

## Configure OpenCode

Add to `opencode.json`:

```json
{
  "mcp": {
    "brsapi": {
      "type": "local",
      "command": ["dotnet", "run", "--project", "D:\\brsapi-mcp\\BrsApiMcp.csproj", "--no-build"],
      "environment": {
        "BRSAPI_KEY": "YOUR_BRSAPI_KEY"
      },
      "enabled": true
    }
  }
}
```

For a remote HTTP deployment, configure a remote MCP server pointing at `https://your-host/mcp` with header `X-BrsApi-Key`.

## Configure Claude Desktop (example)

```json
{
  "mcpServers": {
    "brsapi": {
      "command": "dotnet",
      "args": ["run", "--project", "D:\\brsapi-mcp\\BrsApiMcp.csproj", "--no-build"],
      "env": {
        "BRSAPI_KEY": "YOUR_BRSAPI_KEY"
      }
    }
  }
}
```

## Tools

| Tool | Purpose | Parameters |
|---|---|---|
| `brsapi_all_symbols` | TSETMC snapshot of all symbols | `type` (1–5, default 1), `refresh` |
| `brsapi_symbol` | Full detail for one symbol | `l18`, `refresh` |
| `brsapi_index` | Market indices | `type` (1=TSE, 2=FaraBourse, 3=selected), `refresh` |
| `brsapi_etf_nav` | ETF issue/redemption NAV | `l18`, `refresh` |
| `brsapi_option` | All TSE option contracts | `refresh` |
| `brsapi_transaction` | Tick-by-tick trades | `l18`, `date?` (Jalali `YYYY-MM-DD`), `refresh` |
| `brsapi_history` | Daily history | `l18`, `type` (0=price, 1=real/legal), `refresh` |
| `brsapi_candlestick` | OHLCV candles | `l18`, `type` (1=intraday 2-min, 2=unadjusted, 3=adjusted), `refresh` |
| `brsapi_shareholder` | Major shareholders | `l18`, `date?`, `refresh` |
| `brsapi_codal` | Search Codal announcements (v2) | `l18?`, `l30?`, `title?`, `dateStart?`, `dateEnd?`, `dateField?`, `page`, `refresh` |
| `brsapi_ime_futures` | IME futures snapshot | `refresh` |
| `brsapi_ime_option` | IME option contracts | `refresh` |
| `brsapi_ime_certificate` | IME commodity certificates | `refresh` |
| `brsapi_ime_fund` | IME commodity funds | `refresh` |
| `brsapi_ime_physical` | IME physical trade stats | `dateStart?`, `dateEnd?`, `refresh` |
| `brsapi_commodity` | Global commodity prices | `refresh` |

`refresh: true` bypasses the cache for that call.

## Environment variables

| Variable | Default | Description |
|---|---|---|
| `BRSAPI_KEY` | — | BrsApi key for stdio/local mode (or HTTP fallback if no header is sent). |
| `PORT` | `5099` | HTTP port when `ASPNETCORE_URLS` is not set. |
| `ASPNETCORE_URLS` | `http://localhost:5099` | Explicit listen URL for HTTP mode. |
| `BRSAPI_CACHE_DIR` | `%LOCALAPPDATA%\BrsApiMcp\cache` | Disk cache directory. |
| `BRSAPI_DISABLE_DISK_CACHE` | `false` | Set `true`/`1` to disable disk caching. |
| `BRSAPI_MIN_INTERVAL_MS` | `300` | Minimum gap between consecutive BrsApi calls per key. |

## Caching and quotas

BrsApi daily quotas are small on free plans (for example 20 requests/day on many endpoints, 100/day on index/all-symbols, 1,500/day on commodity). Responses are cached in memory and on disk with endpoint-specific TTLs (30 s for real-time snapshots up to 10 min for historical data). Cache keys include a hash of the API key so keys are not shared between users.

## Docker

```powershell
docker build -t brsapi-mcp .
docker run --rm -p 5099:5099 brsapi-mcp
```

Then send `X-BrsApi-Key` on MCP requests.

## Project layout

```
Program.cs                     Entry point (stdio by default, --http for HTTP)
HttpHost.cs                    ASP.NET Core Streamable HTTP host
ServiceRegistration.cs         DI registrations
Services/BrsApiClient.cs       HTTP client, URL encoding, caching, pacing
Services/BrsApiKeyProvider.cs  Key resolution (headers or env)
Services/BrsApiCache.cs        Memory + disk cache
Services/BrsApiRateLimiter.cs  Per-key minimum request interval
Tools/BrsApiTools.cs           MCP tool definitions
```

## Notes

- Dates are Jalali (`YYYY-MM-DD`) with hyphens.
- The gold/currency APIs were discontinued by BrsApi (per their announcements); they are not included.
- `brsapi_all_symbols` can return a very large payload; prefer `brsapi_symbol` for a single symbol.
