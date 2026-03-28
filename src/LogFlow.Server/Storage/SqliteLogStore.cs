using System.Reflection;
using System.Text;
using System.Text.Json;
using Dapper;
using LogFlow.Server.Configuration;
using LogFlow.Server.Core;
using Microsoft.Data.Sqlite;

namespace LogFlow.Server.Storage;

public class SqliteLogStore : ILogStore
{
    private readonly string _connectionString;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public SqliteLogStore(ServerOptions options)
    {
        _connectionString = $"Data Source={options.DatabasePath}";
    }

    private SqliteConnection CreateConnection()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        return conn;
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync("PRAGMA journal_mode=WAL;");
        await conn.ExecuteAsync("PRAGMA foreign_keys=ON;");

        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = assembly.GetManifestResourceNames()
            .First(n => n.EndsWith("InitialSchema.sql"));

        using var stream = assembly.GetManifestResourceStream(resourceName)!;
        using var reader = new StreamReader(stream);
        var sql = await reader.ReadToEndAsync(ct);

        await conn.ExecuteAsync(sql);
    }

    public async Task InsertAsync(LogEvent logEvent, CancellationToken ct = default)
    {
        using var conn = CreateConnection();
        using var tx = conn.BeginTransaction();

        await InsertEventAsync(conn, logEvent, tx);
        tx.Commit();
    }

    public async Task InsertBatchAsync(IEnumerable<LogEvent> events, CancellationToken ct = default)
    {
        using var conn = CreateConnection();
        using var tx = conn.BeginTransaction();

        foreach (var logEvent in events)
        {
            await InsertEventAsync(conn, logEvent, tx);
        }

        tx.Commit();
    }

    private static async Task InsertEventAsync(SqliteConnection conn, LogEvent logEvent, SqliteTransaction tx)
    {
        var propertiesJson = logEvent.Properties != null
            ? JsonSerializer.Serialize(logEvent.Properties, JsonOptions)
            : null;
        var tagsJson = logEvent.Tags != null
            ? JsonSerializer.Serialize(logEvent.Tags, JsonOptions)
            : null;

        await conn.ExecuteAsync(
            """
            INSERT INTO log_events (id, timestamp, level, level_ord, message, message_template, properties, tags, source)
            VALUES (@Id, @Timestamp, @Level, @LevelOrd, @Message, @MessageTemplate, @Properties, @Tags, @Source)
            """,
            new
            {
                logEvent.Id,
                Timestamp = logEvent.Timestamp.ToString("o"),
                logEvent.Level,
                LevelOrd = logEvent.LevelOrdinal,
                logEvent.Message,
                logEvent.MessageTemplate,
                Properties = propertiesJson,
                Tags = tagsJson,
                logEvent.Source
            },
            tx);

        if (logEvent.Tags is { Count: > 0 })
        {
            foreach (var tag in logEvent.Tags)
            {
                await conn.ExecuteAsync(
                    "INSERT INTO log_tags (event_id, tag) VALUES (@EventId, @Tag)",
                    new { EventId = logEvent.Id, Tag = tag },
                    tx);
            }
        }
    }

    public async Task<SearchResult> QueryAsync(LogQuery query, CancellationToken ct = default)
    {
        using var conn = CreateConnection();

        var where = new StringBuilder();
        var parameters = new DynamicParameters();
        var conditions = new List<string>();
        var useFts = !string.IsNullOrWhiteSpace(query.Q);

        if (useFts)
        {
            conditions.Add("e.id IN (SELECT id FROM log_fts WHERE log_fts MATCH @Q)");
            parameters.Add("Q", query.Q);
        }

        if (!string.IsNullOrWhiteSpace(query.Level))
        {
            conditions.Add("e.level_ord >= @MinLevel");
            parameters.Add("MinLevel", LogEvent.LevelToOrdinal(query.Level));
        }

        if (query.Levels is { Count: > 0 })
        {
            var levelPlaceholders = query.Levels.Select((l, i) => $"@Level{i}").ToList();
            conditions.Add($"e.level IN ({string.Join(", ", levelPlaceholders)})");
            for (var i = 0; i < query.Levels.Count; i++)
                parameters.Add($"Level{i}", query.Levels[i]);
        }

        if (query.From.HasValue)
        {
            conditions.Add("e.timestamp >= @From");
            parameters.Add("From", query.From.Value.ToString("o"));
        }

        if (query.To.HasValue)
        {
            conditions.Add("e.timestamp <= @To");
            parameters.Add("To", query.To.Value.ToString("o"));
        }

        if (query.Tags is { Count: > 0 })
        {
            var tagPlaceholders = query.Tags.Select((t, i) => $"@Tag{i}").ToList();
            conditions.Add($"e.id IN (SELECT event_id FROM log_tags WHERE tag IN ({string.Join(", ", tagPlaceholders)}))");
            for (var i = 0; i < query.Tags.Count; i++)
                parameters.Add($"Tag{i}", query.Tags[i]);
        }

        if (!string.IsNullOrWhiteSpace(query.Source))
        {
            conditions.Add("e.source LIKE @Source");
            parameters.Add("Source", $"%{query.Source}%");
        }

        var whereClause = conditions.Count > 0
            ? "WHERE " + string.Join(" AND ", conditions)
            : "";

        // Validate sort column to prevent SQL injection
        var sortColumn = query.SortBy?.ToLowerInvariant() switch
        {
            "timestamp" => "e.timestamp",
            "level"     => "e.level_ord",
            "source"    => "e.source",
            _           => "e.timestamp"
        };
        var sortDir = query.SortDir?.ToLowerInvariant() == "asc" ? "ASC" : "DESC";

        var offset = (query.Page - 1) * query.PageSize;
        parameters.Add("Limit", query.PageSize);
        parameters.Add("Offset", offset);

        var countSql = $"SELECT COUNT(*) FROM log_events e {whereClause}";
        var total = await conn.ExecuteScalarAsync<int>(countSql, parameters);

        var dataSql = $"""
            SELECT e.id, e.timestamp, e.level, e.message, e.message_template, e.properties, e.tags, e.source
            FROM log_events e
            {whereClause}
            ORDER BY {sortColumn} {sortDir}
            LIMIT @Limit OFFSET @Offset
            """;

        var rows = await conn.QueryAsync<EventRow>(dataSql, parameters);

        var items = rows.Select(r => new LogEvent
        {
            Id = r.Id,
            Timestamp = DateTime.Parse(r.Timestamp).ToUniversalTime(),
            Level = r.Level,
            Message = r.Message,
            MessageTemplate = r.Message_Template,
            Properties = r.Properties != null
                ? JsonSerializer.Deserialize<Dictionary<string, object?>>(r.Properties, JsonOptions)
                : null,
            Tags = r.Tags != null
                ? JsonSerializer.Deserialize<List<string>>(r.Tags, JsonOptions)
                : null,
            Source = r.Source
        }).ToList();

        return new SearchResult
        {
            Total = total,
            Page = query.Page,
            PageSize = query.PageSize,
            Items = items
        };
    }

    public async Task<IEnumerable<string>> GetTagsAsync(CancellationToken ct = default)
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<string>("SELECT DISTINCT tag FROM log_tags ORDER BY tag");
    }

    public async Task<IEnumerable<string>> GetSourcesAsync(CancellationToken ct = default)
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<string>(
            "SELECT DISTINCT source FROM log_events WHERE source IS NOT NULL ORDER BY source");
    }

    public async Task<LogStatsDto> GetStatsAsync(CancellationToken ct = default)
    {
        using var conn = CreateConnection();

        var total = await conn.ExecuteScalarAsync<long>("SELECT COUNT(*) FROM log_events");

        var byLevel = (await conn.QueryAsync<(string Level, long Count)>(
            "SELECT level, COUNT(*) as Count FROM log_events GROUP BY level"))
            .ToDictionary(x => x.Level, x => x.Count);

        var bySource = (await conn.QueryAsync<(string Source, long Count)>(
            "SELECT COALESCE(source, '(none)') as Source, COUNT(*) as Count FROM log_events GROUP BY source"))
            .ToDictionary(x => x.Source, x => x.Count);

        var oneMinuteAgo = DateTime.UtcNow.AddMinutes(-1).ToString("o");
        var recentCount = await conn.ExecuteScalarAsync<long>(
            "SELECT COUNT(*) FROM log_events WHERE timestamp >= @Since",
            new { Since = oneMinuteAgo });

        return new LogStatsDto
        {
            Total = total,
            ByLevel = byLevel,
            BySource = bySource,
            RecentRate = recentCount
        };
    }

    public async Task PurgeOldEventsAsync(int retentionDays, CancellationToken ct = default)
    {
        using var conn = CreateConnection();
        var cutoff = DateTime.UtcNow.AddDays(-retentionDays).ToString("o");

        await conn.ExecuteAsync(
            "DELETE FROM log_tags WHERE event_id IN (SELECT id FROM log_events WHERE timestamp < @Cutoff)",
            new { Cutoff = cutoff });

        await conn.ExecuteAsync(
            "DELETE FROM log_events WHERE timestamp < @Cutoff",
            new { Cutoff = cutoff });
    }

    // Internal row type for Dapper mapping (snake_case columns)
    private class EventRow
    {
        public string Id { get; set; } = "";
        public string Timestamp { get; set; } = "";
        public string Level { get; set; } = "";
        public string Message { get; set; } = "";
        public string? Message_Template { get; set; }
        public string? Properties { get; set; }
        public string? Tags { get; set; }
        public string? Source { get; set; }
    }
}
