# LogFlow — Seq-Style Standalone Logger
## Claude Code Working Plan

---

## 🎯 Project Overview

Build **LogFlow**: a standalone, self-contained structured log server inspired by Seq.
- Single executable, zero external dependencies (uses embedded SQLite)
- Configurable IP/port via `appsettings.json` or environment variables
- Standard severity levels: Trace, Debug, Information, Warning, Error, Fatal
- Client NuGet library with `ILogger<T>` integration — easy to plug into any .NET app
- Web UI with real-time tail, search, filters, sort, and tag browsing

---

## 📁 Solution Structure

```
LogFlow/
├── LogFlow.sln
├── src/
│   ├── LogFlow.Server/              # ASP.NET Core standalone server
│   │   ├── Program.cs
│   │   ├── appsettings.json
│   │   ├── appsettings.Development.json
│   │   ├── LogFlow.Server.csproj
│   │   ├── Api/
│   │   │   ├── LogsController.cs    # Ingest + Query REST endpoints
│   │   │   └── StreamController.cs  # SSE live tail endpoint
│   │   ├── Core/
│   │   │   ├── LogEvent.cs          # Core domain model
│   │   │   ├── LogLevel.cs          # Enum: Trace/Debug/Info/Warning/Error/Fatal
│   │   │   ├── LogQuery.cs          # Search/filter/sort model
│   │   │   └── SearchResult.cs
│   │   ├── Pipeline/
│   │   │   ├── IngestionPipeline.cs # Channel-based async pipeline
│   │   │   └── LogProcessor.cs      # Validates, enriches, dispatches
│   │   ├── Storage/
│   │   │   ├── ILogStore.cs
│   │   │   ├── SqliteLogStore.cs    # SQLite + Dapper implementation
│   │   │   └── Migrations/
│   │   │       └── InitialSchema.sql
│   │   ├── Streaming/
│   │   │   └── LogBroadcaster.cs   # SSE broadcaster (IHostedService)
│   │   ├── Configuration/
│   │   │   └── ServerOptions.cs
│   │   └── wwwroot/                 # Embedded React SPA (built output)
│   │
│   ├── LogFlow.Client/              # Client library (NuGet-able)
│   │   ├── LogFlow.Client.csproj
│   │   ├── LogFlowClient.cs         # Core HTTP sender
│   │   ├── LogFlowOptions.cs        # ServerUrl, ApiKey, BatchSize, FlushInterval
│   │   ├── LogFlowLogger.cs         # ILogger<T> implementation
│   │   ├── LogFlowLoggerProvider.cs # ILoggerProvider
│   │   ├── LogFlowSink.cs           # Optional Serilog sink
│   │   ├── BatchingQueue.cs         # In-memory buffer + auto-flush
│   │   └── Extensions/
│   │       └── LoggingBuilderExtensions.cs  # .AddLogFlow(options => ...)
│   │
│   └── LogFlow.Web/                 # React frontend (Vite + TypeScript)
│       ├── package.json
│       ├── vite.config.ts
│       ├── src/
│       │   ├── main.tsx
│       │   ├── App.tsx
│       │   ├── api/
│       │   │   ├── client.ts        # Fetch wrapper
│       │   │   └── types.ts         # LogEvent, LogQuery, SearchResult
│       │   ├── components/
│       │   │   ├── LogTable.tsx     # Virtualized log list
│       │   │   ├── LogRow.tsx       # Single log entry row
│       │   │   ├── LogDetail.tsx    # Expanded log detail panel
│       │   │   ├── SearchBar.tsx    # Filter/search input
│       │   │   ├── SeverityFilter.tsx
│       │   │   ├── TagBrowser.tsx   # Tag cloud/list sidebar
│       │   │   ├── LiveTail.tsx     # SSE-connected live stream
│       │   │   └── SortControls.tsx
│       │   ├── hooks/
│       │   │   ├── useLogs.ts       # Query hook
│       │   │   └── useLiveTail.ts   # SSE hook
│       │   └── store/
│       │       └── logStore.ts      # Zustand store
│       └── dist/                    # Built output → copied to Server/wwwroot
│
└── tests/
    ├── LogFlow.Server.Tests/
    └── LogFlow.Client.Tests/
```

---

## 🔌 API Contract

### Ingest Endpoint
```
POST /api/logs
Content-Type: application/json

{
  "timestamp": "2025-01-01T12:00:00.000Z",   // optional, server fills if missing
  "level": "Warning",                          // Trace|Debug|Information|Warning|Error|Fatal
  "message": "User {UserId} login failed",
  "messageTemplate": "User {UserId} login failed",
  "properties": {                              // structured key-value pairs
    "UserId": 42,
    "IP": "192.168.1.1"
  },
  "tags": ["auth", "security"],               // optional string tags
  "source": "MyApp.AuthService"               // optional source/app name
}
```

**Batch ingest:**
```
POST /api/logs/batch
Content-Type: application/json

[ { ...event }, { ...event } ]
```

### Query Endpoint
```
GET /api/logs?
  q=login+failed          // full-text search across message + properties
  &level=Warning          // minimum severity level
  &levels=Warning,Error   // exact levels (comma-separated)
  &from=2025-01-01T00:00Z // time range start
  &to=2025-01-01T23:59Z   // time range end
  &tags=auth,security     // match ANY of these tags
  &source=MyApp           // filter by source
  &sortBy=timestamp       // timestamp|level|source
  &sortDir=desc           // asc|desc
  &page=1
  &pageSize=50

Response:
{
  "total": 1234,
  "page": 1,
  "pageSize": 50,
  "items": [ { ...LogEvent } ]
}
```

### Tags Endpoint
```
GET /api/tags           → string[]         // all known tags with counts
GET /api/sources        → string[]         // all known sources
GET /api/stats          → { total, byLevel, bySource, recentRate }
```

### Live Tail (SSE)
```
GET /api/stream?level=Warning&tags=auth&source=MyApp
Accept: text/event-stream

data: { ...LogEvent }\n\n
data: { ...LogEvent }\n\n
```

---

## 🗄️ Database Schema (SQLite)

```sql
-- Migration: 001_InitialSchema.sql

CREATE TABLE IF NOT EXISTS log_events (
    id          TEXT PRIMARY KEY,           -- ULID (sortable)
    timestamp   TEXT NOT NULL,              -- ISO 8601
    level       TEXT NOT NULL,              -- Trace|Debug|Information|Warning|Error|Fatal
    level_ord   INTEGER NOT NULL,           -- 0-5 for numeric sort/filter
    message     TEXT NOT NULL,
    message_template TEXT,
    properties  TEXT,                       -- JSON blob
    tags        TEXT,                       -- JSON array of strings
    source      TEXT,
    created_at  TEXT DEFAULT (datetime('now'))
);

CREATE INDEX IF NOT EXISTS idx_timestamp  ON log_events(timestamp DESC);
CREATE INDEX IF NOT EXISTS idx_level_ord  ON log_events(level_ord);
CREATE INDEX IF NOT EXISTS idx_source     ON log_events(source);
CREATE INDEX IF NOT EXISTS idx_created_at ON log_events(created_at DESC);

-- Full text search
CREATE VIRTUAL TABLE IF NOT EXISTS log_fts USING fts5(
    id UNINDEXED,
    message,
    properties,
    source,
    content='log_events',
    content_rowid='rowid'
);

CREATE TRIGGER IF NOT EXISTS log_events_ai AFTER INSERT ON log_events BEGIN
    INSERT INTO log_fts(rowid, id, message, properties, source)
    VALUES (new.rowid, new.id, new.message, new.properties, new.source);
END;

CREATE TABLE IF NOT EXISTS log_tags (
    event_id    TEXT NOT NULL REFERENCES log_events(id) ON DELETE CASCADE,
    tag         TEXT NOT NULL
);
CREATE INDEX IF NOT EXISTS idx_tags_tag ON log_tags(tag);
CREATE INDEX IF NOT EXISTS idx_tags_event ON log_tags(event_id);
```

---

## ⚙️ Configuration (appsettings.json)

```json
{
  "LogFlow": {
    "Host": "0.0.0.0",
    "Port": 5341,
    "ApiKey": "",
    "DatabasePath": "logflow.db",
    "RetentionDays": 30,
    "MaxBatchSize": 1000,
    "EnableCors": true,
    "CorsOrigins": ["*"]
  },
  "Logging": {
    "LogLevel": {
      "Default": "Warning"
    }
  }
}
```

Environment variable overrides: `LOGFLOW__PORT=5341`, `LOGFLOW__APIKEY=secret`

---

## 🧩 Step-by-Step Build Tasks

### PHASE 1 — Solution Bootstrap

**Task 1.1 — Create solution and projects**
```bash
dotnet new sln -n LogFlow
dotnet new webapi -n LogFlow.Server -o src/LogFlow.Server --no-openapi
dotnet new classlib -n LogFlow.Client -o src/LogFlow.Client
dotnet new xunit -n LogFlow.Server.Tests -o tests/LogFlow.Server.Tests
dotnet new xunit -n LogFlow.Client.Tests -o tests/LogFlow.Client.Tests
dotnet sln add src/LogFlow.Server src/LogFlow.Client tests/LogFlow.Server.Tests tests/LogFlow.Client.Tests
```

**Task 1.2 — Add NuGet packages**

LogFlow.Server:
```xml
<PackageReference Include="Dapper" Version="2.*" />
<PackageReference Include="Microsoft.Data.Sqlite" Version="8.*" />
<PackageReference Include="Ulid" Version="1.*" />
<PackageReference Include="Serilog.AspNetCore" Version="8.*" />
```

LogFlow.Client:
```xml
<PackageReference Include="Microsoft.Extensions.Logging.Abstractions" Version="8.*" />
<PackageReference Include="Serilog" Version="3.*" />
<PackageReference Include="System.Threading.Channels" Version="8.*" />
```

**Task 1.3 — Configure Server as self-contained executable**
In `LogFlow.Server.csproj`:
```xml
<PropertyGroup>
  <OutputType>Exe</OutputType>
  <TargetFramework>net9.0</TargetFramework>
  <SelfContained>false</SelfContained>
  <PublishSingleFile>true</PublishSingleFile>
  <RuntimeIdentifiers>win-x64;linux-x64;osx-x64</RuntimeIdentifiers>
</PropertyGroup>
```

---

### PHASE 2 — Core Domain Models

**Task 2.1 — Create `LogEvent.cs`**
```csharp
public class LogEvent
{
    public string Id { get; set; } = Ulid.NewUlid().ToString();
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string Level { get; set; } = "Information";
    public int LevelOrdinal => LevelToOrdinal(Level);
    public string Message { get; set; } = string.Empty;
    public string? MessageTemplate { get; set; }
    public Dictionary<string, object?>? Properties { get; set; }
    public List<string>? Tags { get; set; }
    public string? Source { get; set; }

    public static int LevelToOrdinal(string level) => level switch
    {
        "Trace"       => 0,
        "Debug"       => 1,
        "Information" => 2,
        "Warning"     => 3,
        "Error"       => 4,
        "Fatal"       => 5,
        _             => 2
    };
}
```

**Task 2.2 — Create `LogQuery.cs`**
```csharp
public class LogQuery
{
    public string? Q { get; set; }            // full text
    public string? Level { get; set; }        // minimum level
    public List<string>? Levels { get; set; } // exact levels
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public List<string>? Tags { get; set; }
    public string? Source { get; set; }
    public string SortBy { get; set; } = "timestamp";
    public string SortDir { get; set; } = "desc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public class SearchResult
{
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public List<LogEvent> Items { get; set; } = [];
}
```

---

### PHASE 3 — Storage Layer

**Task 3.1 — Create `ILogStore.cs`**
```csharp
public interface ILogStore
{
    Task InsertAsync(LogEvent logEvent, CancellationToken ct = default);
    Task InsertBatchAsync(IEnumerable<LogEvent> events, CancellationToken ct = default);
    Task<SearchResult> QueryAsync(LogQuery query, CancellationToken ct = default);
    Task<IEnumerable<string>> GetTagsAsync(CancellationToken ct = default);
    Task<IEnumerable<string>> GetSourcesAsync(CancellationToken ct = default);
    Task<LogStatsDto> GetStatsAsync(CancellationToken ct = default);
    Task PurgeOldEventsAsync(int retentionDays, CancellationToken ct = default);
}
```

**Task 3.2 — Implement `SqliteLogStore.cs`**

- `InitializeAsync()`: run the migration SQL on startup
- `InsertAsync()`: insert into `log_events` + insert rows into `log_tags` for each tag
- `InsertBatchAsync()`: wrap in a single transaction
- `QueryAsync()`: build dynamic SQL from LogQuery:
  - Apply FTS via `log_fts` when `Q` is provided
  - Apply `level_ord >= ?` for minimum level filter
  - Apply `level IN (?,?,?)` when explicit levels given
  - Apply `timestamp BETWEEN ? AND ?` for time range
  - Apply `id IN (SELECT event_id FROM log_tags WHERE tag IN (...))` for tag filter
  - Apply `source LIKE ?` for source filter
  - ORDER BY the specified column and direction
  - LIMIT + OFFSET for pagination
  - Run COUNT(*) with same filters for `total`
- Deserialize `properties` JSON and `tags` JSON arrays back to objects

---

### PHASE 4 — Ingestion Pipeline

**Task 4.1 — Create `IngestionPipeline.cs`** (IHostedService)
```csharp
// Use System.Threading.Channels.Channel<LogEvent> (unbounded or bounded)
// BackgroundService reads from channel and calls ILogStore.InsertBatchAsync()
// Batch up to MaxBatchSize events or flush every 200ms, whichever comes first
// After flushing, notify LogBroadcaster with the new events
```

Key logic:
- `Channel<LogEvent>.CreateBounded(new BoundedChannelOptions(10000) { FullMode = BoundedChannelFullMode.DropOldest })`
- Expose `ValueTask EnqueueAsync(LogEvent e)` for the controller to call
- Drain loop: use `WaitToReadAsync` + batch collect with a timeout

---

### PHASE 5 — SSE Live Tail

**Task 5.1 — Create `LogBroadcaster.cs`** (Singleton)
```csharp
// Maintains a ConcurrentDictionary<string, ChannelWriter<LogEvent>> of active SSE clients
// Exposes: Subscribe(clientId, filter) → IAsyncEnumerable<LogEvent>
//          Unsubscribe(clientId)
//          Broadcast(IEnumerable<LogEvent> events) — called by pipeline after flush
// Filter struct: { MinLevel, Tags, Source }
// Only push events to subscribers that match their filter
```

**Task 5.2 — Create `StreamController.cs`**
```csharp
[HttpGet("/api/stream")]
public async Task StreamLogs([FromQuery] StreamFilter filter, CancellationToken ct)
{
    Response.Headers["Content-Type"] = "text/event-stream";
    Response.Headers["Cache-Control"] = "no-cache";
    Response.Headers["X-Accel-Buffering"] = "no";

    var clientId = Guid.NewGuid().ToString();
    await foreach (var logEvent in _broadcaster.Subscribe(clientId, filter).WithCancellation(ct))
    {
        var json = JsonSerializer.Serialize(logEvent);
        await Response.WriteAsync($"data: {json}\n\n", ct);
        await Response.Body.FlushAsync(ct);
    }
    _broadcaster.Unsubscribe(clientId);
}
```

---

### PHASE 6 — REST API Controllers

**Task 6.1 — Create `LogsController.cs`**

```csharp
// POST /api/logs          → single event ingest
// POST /api/logs/batch    → batch ingest (up to MaxBatchSize)
// GET  /api/logs          → query with LogQuery binding from query string
// GET  /api/tags          → list all tags
// GET  /api/sources       → list all sources
// GET  /api/stats         → stats DTO
```

- Validate ApiKey from header `X-Api-Key` if configured
- On ingest: fill missing `Id`, `Timestamp` server-side
- Enqueue to `IngestionPipeline` — return `202 Accepted` immediately (do not wait for DB write)

---

### PHASE 7 — Server Bootstrap (Program.cs)

```csharp
var builder = WebApplication.CreateBuilder(args);

// Bind config
var cfg = builder.Configuration.GetSection("LogFlow").Get<ServerOptions>()!;

// Services
builder.Services.AddSingleton<ILogStore, SqliteLogStore>();
builder.Services.AddSingleton<LogBroadcaster>();
builder.Services.AddSingleton<IngestionPipeline>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<IngestionPipeline>());
builder.Services.AddControllers();

if (cfg.EnableCors)
    builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
        p.WithOrigins(cfg.CorsOrigins).AllowAnyMethod().AllowAnyHeader()));

// Listen on configured host:port
builder.WebHost.UseUrls($"http://{cfg.Host}:{cfg.Port}");

var app = builder.Build();

// Initialize DB
await app.Services.GetRequiredService<ILogStore>().InitializeAsync();

// Schedule retention job (daily)
// app.Services... use IHostedService or simple Timer

app.UseCors();
app.UseStaticFiles();           // serve React SPA from wwwroot
app.MapControllers();
app.MapFallbackToFile("index.html");   // SPA fallback

// Retention background timer
var retention = new Timer(async _ =>
{
    using var scope = app.Services.CreateScope();
    var store = scope.ServiceProvider.GetRequiredService<ILogStore>();
    await store.PurgeOldEventsAsync(cfg.RetentionDays);
}, null, TimeSpan.Zero, TimeSpan.FromHours(24));

app.Run();
```

---

### PHASE 8 — Client Library

**Task 8.1 — Create `LogFlowOptions.cs`**
```csharp
public class LogFlowOptions
{
    public string ServerUrl { get; set; } = "http://localhost:5341";
    public string? ApiKey { get; set; }
    public int BatchSize { get; set; } = 100;
    public TimeSpan FlushInterval { get; set; } = TimeSpan.FromSeconds(2);
    public string? DefaultSource { get; set; }
    public LogLevel MinimumLevel { get; set; } = LogLevel.Information;
}
```

**Task 8.2 — Create `LogFlowClient.cs`** (low-level sender)
```csharp
// HttpClient with base address from options
// Task SendBatchAsync(IEnumerable<LogEventDto> events)
//   → POST /api/logs/batch with JSON body
//   → adds X-Api-Key header if configured
//   → fire-and-forget friendly, swallows exceptions (logs to console as fallback)
```

**Task 8.3 — Create `BatchingQueue.cs`**
```csharp
// Channel<LogEventDto> (bounded, 50000)
// Timer-based and size-based auto-flush to LogFlowClient.SendBatchAsync()
// IAsyncDisposable — flush on dispose
```

**Task 8.4 — Create `LogFlowLogger.cs` + `LogFlowLoggerProvider.cs`**
```csharp
// LogFlowLogger implements ILogger
// Log() → maps Microsoft.Extensions.Logging.LogLevel to LogFlow level string
//       → builds LogEventDto from state + exception
//       → enqueues to BatchingQueue

// LogFlowLoggerProvider implements ILoggerProvider
// Creates and caches LogFlowLogger instances per category name
// Category name → Source field
```

**Task 8.5 — Create `LoggingBuilderExtensions.cs`**
```csharp
public static ILoggingBuilder AddLogFlow(
    this ILoggingBuilder builder,
    Action<LogFlowOptions> configure)
{
    var options = new LogFlowOptions();
    configure(options);
    builder.Services.AddSingleton(options);
    builder.Services.AddSingleton<BatchingQueue>();
    builder.Services.AddSingleton<LogFlowClient>();
    builder.Services.AddSingleton<ILoggerProvider, LogFlowLoggerProvider>();
    return builder;
}
```

**Usage in any .NET app:**
```csharp
builder.Logging.AddLogFlow(opt =>
{
    opt.ServerUrl = "http://localhost:5341";
    opt.ApiKey = "secret";
    opt.DefaultSource = "MyApp";
    opt.MinimumLevel = LogLevel.Debug;
});
```

---

### PHASE 9 — React Frontend

**Task 9.1 — Scaffold project**
```bash
cd src/LogFlow.Web
npm create vite@latest . -- --template react-ts
npm install zustand react-virtual @tanstack/react-query date-fns
```

**Task 9.2 — Build `types.ts`**
```typescript
export type LogLevel = 'Trace' | 'Debug' | 'Information' | 'Warning' | 'Error' | 'Fatal';

export interface LogEvent {
  id: string;
  timestamp: string;
  level: LogLevel;
  message: string;
  messageTemplate?: string;
  properties?: Record<string, unknown>;
  tags?: string[];
  source?: string;
}

export interface LogQuery {
  q?: string;
  level?: LogLevel;
  levels?: LogLevel[];
  from?: string;
  to?: string;
  tags?: string[];
  source?: string;
  sortBy?: 'timestamp' | 'level' | 'source';
  sortDir?: 'asc' | 'desc';
  page?: number;
  pageSize?: number;
}

export interface SearchResult {
  total: number;
  page: number;
  pageSize: number;
  items: LogEvent[];
}
```

**Task 9.3 — UI Components to build**

| Component | Description |
|---|---|
| `App.tsx` | Layout: sidebar (tags) + main (search bar + log table + detail panel) |
| `SearchBar.tsx` | Text input for `q`, date range pickers for `from/to`, source input |
| `SeverityFilter.tsx` | 6 toggle buttons (Trace/Debug/Info/Warning/Error/Fatal), color-coded |
| `TagBrowser.tsx` | Sidebar list of all tags with counts; click to add to filter |
| `SortControls.tsx` | Dropdown (timestamp/level/source) + asc/desc toggle |
| `LogTable.tsx` | Virtualized list of `LogRow` components using `@tanstack/react-virtual` |
| `LogRow.tsx` | Compact row: colored level badge, timestamp, source, message preview, tag chips |
| `LogDetail.tsx` | Slide-in panel: full message, rendered properties as key-value table, all tags |
| `LiveTail.tsx` | Toggle button; when on, connects SSE and prepends events in real time |
| `StatsBar.tsx` | Top bar: total events, events/min, level breakdown counts |

**Task 9.4 — Color scheme for severity levels**
```typescript
const LEVEL_COLORS = {
  Trace:       '#6b7280',  // gray
  Debug:       '#3b82f6',  // blue
  Information: '#10b981',  // green
  Warning:     '#f59e0b',  // amber
  Error:       '#ef4444',  // red
  Fatal:       '#7c3aed',  // purple
};
```

**Task 9.5 — Live Tail hook**
```typescript
export function useLiveTail(filter: StreamFilter, enabled: boolean) {
  const [events, setEvents] = useState<LogEvent[]>([]);

  useEffect(() => {
    if (!enabled) return;
    const params = new URLSearchParams(filter as any);
    const es = new EventSource(`/api/stream?${params}`);
    es.onmessage = (e) => {
      const event: LogEvent = JSON.parse(e.data);
      setEvents(prev => [event, ...prev].slice(0, 500)); // keep last 500
    };
    return () => es.close();
  }, [enabled, JSON.stringify(filter)]);

  return events;
}
```

**Task 9.6 — Build and embed frontend**
```bash
# Add to LogFlow.Server.csproj:
<Target Name="BuildFrontend" BeforeTargets="Build">
  <Exec Command="npm run build" WorkingDirectory="../LogFlow.Web" />
  <ItemGroup>
    <Content Include="../LogFlow.Web/dist/**" CopyToOutputDirectory="PreserveNewest"
             Link="wwwroot/%(RecursiveDir)%(Filename)%(Extension)" />
  </ItemGroup>
</Target>
```

---

### PHASE 10 — Tests

**Task 10.1 — Server unit tests**
- `SqliteLogStoreTests`: insert + query with each filter type, FTS search, tag filter, sort, pagination
- `IngestionPipelineTests`: enqueue + batch flush timing
- `LogBroadcasterTests`: subscribe, broadcast, filter matching

**Task 10.2 — Client unit tests**
- `BatchingQueueTests`: flush on size threshold, flush on interval, flush on dispose
- `LogFlowLoggerTests`: level mapping, property extraction, source from category

---

### PHASE 11 — Build & Publish

**Task 11.1 — Publish scripts**

`publish-win.sh`:
```bash
dotnet publish src/LogFlow.Server -c Release -r win-x64 --self-contained false \
  -p:PublishSingleFile=true -o dist/win-x64
```

`publish-linux.sh`:
```bash
dotnet publish src/LogFlow.Server -c Release -r linux-x64 --self-contained true \
  -p:PublishSingleFile=true -o dist/linux-x64
```

**Task 11.2 — Dockerfile (optional)**
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 5341

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["src/LogFlow.Server/LogFlow.Server.csproj", "LogFlow.Server/"]
COPY ["src/LogFlow.Web/", "../LogFlow.Web/"]
RUN apt-get update && apt-get install -y nodejs npm
RUN dotnet restore "LogFlow.Server/LogFlow.Server.csproj"
COPY src/ .
RUN dotnet publish "LogFlow.Server/LogFlow.Server.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "LogFlow.Server.dll"]
```

---

## 🚦 Build Order (for Claude Code sessions)

Execute phases in this order — each phase should compile and pass tests before moving on:

1. ✅ Phase 1: Solution + Projects + Packages
2. ✅ Phase 2: Domain Models (LogEvent, LogQuery, SearchResult)
3. ✅ Phase 3: Storage Layer (ILogStore + SqliteLogStore + migrations)
4. ✅ Phase 4: Ingestion Pipeline (Channel-based background service)
5. ✅ Phase 5: SSE Broadcaster
6. ✅ Phase 6: REST Controllers
7. ✅ Phase 7: Program.cs wiring
8. ✅ Phase 8: Client Library (all 5 tasks)
9. ✅ Phase 9: React Frontend
10. ✅ Phase 10: Tests
11. ✅ Phase 11: Publish scripts

---

## 📋 Key Conventions

- **IDs**: Use ULID (lexicographically sortable, time-ordered) — `Ulid.NewUlid().ToString()`
- **Timestamps**: Always store/transmit as ISO 8601 UTC strings
- **JSON**: `System.Text.Json` with `JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }`
- **Errors**: Return `ProblemDetails` (RFC 7807) from controllers
- **ApiKey auth**: Middleware checks `X-Api-Key` header; skip check if `ApiKey` config is empty/null
- **Database**: WAL mode enabled (`PRAGMA journal_mode=WAL`) for better concurrent read performance
- **Batch size**: Default 100 events per HTTP batch from client, 500ms or 100-event flush window on server pipeline

---

## 🧪 Quick Smoke Test After Build

```bash
# Start server
./LogFlow.Server

# Send a test log
curl -X POST http://localhost:5341/api/logs \
  -H "Content-Type: application/json" \
  -d '{"level":"Warning","message":"Test warning","tags":["test"],"source":"smoke-test"}'

# Query it back
curl "http://localhost:5341/api/logs?level=Warning&tags=test"

# Open UI
open http://localhost:5341
```
