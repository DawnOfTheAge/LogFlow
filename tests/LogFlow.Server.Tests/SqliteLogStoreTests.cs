using LogFlow.Server.Configuration;
using LogFlow.Server.Core;
using LogFlow.Server.Storage;

namespace LogFlow.Server.Tests;

public class SqliteLogStoreTests : IAsyncLifetime
{
    private readonly string _dbPath;
    private readonly SqliteLogStore _store;

    public SqliteLogStoreTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"logflow_test_{Guid.NewGuid()}.db");
        _store = new SqliteLogStore(new ServerOptions { DatabasePath = _dbPath });
    }

    public async Task InitializeAsync() => await _store.InitializeAsync();

    public Task DisposeAsync()
    {
        try { File.Delete(_dbPath); } catch { }
        try { File.Delete(_dbPath + "-wal"); } catch { }
        try { File.Delete(_dbPath + "-shm"); } catch { }
        return Task.CompletedTask;
    }

    private LogEvent MakeEvent(string level = "Information", string message = "test", string? source = null, List<string>? tags = null)
    {
        return new LogEvent
        {
            Id = Ulid.NewUlid().ToString(),
            Timestamp = DateTime.UtcNow,
            Level = level,
            Message = message,
            Source = source,
            Tags = tags,
            Properties = new Dictionary<string, object?> { ["key1"] = "value1" }
        };
    }

    [Fact]
    public async Task InsertAndQuery_ReturnsEvent()
    {
        var evt = MakeEvent(message: "hello world");
        await _store.InsertAsync(evt);

        var result = await _store.QueryAsync(new LogQuery());
        Assert.Equal(1, result.Total);
        Assert.Equal("hello world", result.Items[0].Message);
    }

    [Fact]
    public async Task InsertBatch_InsertsMultiple()
    {
        var events = Enumerable.Range(0, 10).Select(i => MakeEvent(message: $"msg {i}")).ToList();
        await _store.InsertBatchAsync(events);

        var result = await _store.QueryAsync(new LogQuery { PageSize = 100 });
        Assert.Equal(10, result.Total);
    }

    [Fact]
    public async Task Query_FullTextSearch()
    {
        await _store.InsertAsync(MakeEvent(message: "user login failed"));
        await _store.InsertAsync(MakeEvent(message: "user login succeeded"));
        await _store.InsertAsync(MakeEvent(message: "system started"));

        var result = await _store.QueryAsync(new LogQuery { Q = "login" });
        Assert.Equal(2, result.Total);
    }

    [Fact]
    public async Task Query_MinimumLevelFilter()
    {
        await _store.InsertAsync(MakeEvent(level: "Debug"));
        await _store.InsertAsync(MakeEvent(level: "Warning"));
        await _store.InsertAsync(MakeEvent(level: "Error"));

        var result = await _store.QueryAsync(new LogQuery { Level = "Warning" });
        Assert.Equal(2, result.Total);
    }

    [Fact]
    public async Task Query_ExactLevelsFilter()
    {
        await _store.InsertAsync(MakeEvent(level: "Debug"));
        await _store.InsertAsync(MakeEvent(level: "Warning"));
        await _store.InsertAsync(MakeEvent(level: "Error"));

        var result = await _store.QueryAsync(new LogQuery { Levels = ["Debug", "Error"] });
        Assert.Equal(2, result.Total);
    }

    [Fact]
    public async Task Query_TimeRangeFilter()
    {
        var old = MakeEvent(message: "old");
        old.Timestamp = DateTime.UtcNow.AddHours(-2);
        var recent = MakeEvent(message: "recent");
        recent.Timestamp = DateTime.UtcNow;

        await _store.InsertBatchAsync([old, recent]);

        var result = await _store.QueryAsync(new LogQuery
        {
            From = DateTime.UtcNow.AddHours(-1)
        });
        Assert.Equal(1, result.Total);
        Assert.Equal("recent", result.Items[0].Message);
    }

    [Fact]
    public async Task Query_TagFilter()
    {
        await _store.InsertAsync(MakeEvent(tags: ["auth", "security"]));
        await _store.InsertAsync(MakeEvent(tags: ["perf"]));
        await _store.InsertAsync(MakeEvent());

        var result = await _store.QueryAsync(new LogQuery { Tags = ["auth"] });
        Assert.Equal(1, result.Total);
    }

    [Fact]
    public async Task Query_SourceFilter()
    {
        await _store.InsertAsync(MakeEvent(source: "MyApp.Auth"));
        await _store.InsertAsync(MakeEvent(source: "MyApp.Orders"));

        var result = await _store.QueryAsync(new LogQuery { Source = "Auth" });
        Assert.Equal(1, result.Total);
    }

    [Fact]
    public async Task Query_SortAscending()
    {
        var e1 = MakeEvent(message: "first");
        e1.Timestamp = DateTime.UtcNow.AddMinutes(-10);
        var e2 = MakeEvent(message: "second");
        e2.Timestamp = DateTime.UtcNow;

        await _store.InsertBatchAsync([e1, e2]);

        var result = await _store.QueryAsync(new LogQuery { SortBy = "timestamp", SortDir = "asc" });
        Assert.Equal("first", result.Items[0].Message);
        Assert.Equal("second", result.Items[1].Message);
    }

    [Fact]
    public async Task Query_Pagination()
    {
        var events = Enumerable.Range(0, 25).Select(i => MakeEvent(message: $"msg {i}")).ToList();
        await _store.InsertBatchAsync(events);

        var page1 = await _store.QueryAsync(new LogQuery { Page = 1, PageSize = 10 });
        Assert.Equal(25, page1.Total);
        Assert.Equal(10, page1.Items.Count);

        var page3 = await _store.QueryAsync(new LogQuery { Page = 3, PageSize = 10 });
        Assert.Equal(5, page3.Items.Count);
    }

    [Fact]
    public async Task GetTags_ReturnsDistinctTags()
    {
        await _store.InsertAsync(MakeEvent(tags: ["auth", "security"]));
        await _store.InsertAsync(MakeEvent(tags: ["auth", "perf"]));

        var tags = (await _store.GetTagsAsync()).ToList();
        Assert.Contains("auth", tags);
        Assert.Contains("security", tags);
        Assert.Contains("perf", tags);
        Assert.Equal(3, tags.Count);
    }

    [Fact]
    public async Task GetSources_ReturnsDistinctSources()
    {
        await _store.InsertAsync(MakeEvent(source: "AppA"));
        await _store.InsertAsync(MakeEvent(source: "AppB"));
        await _store.InsertAsync(MakeEvent(source: "AppA"));

        var sources = (await _store.GetSourcesAsync()).ToList();
        Assert.Equal(2, sources.Count);
    }

    [Fact]
    public async Task GetStats_ReturnsCorrectCounts()
    {
        await _store.InsertAsync(MakeEvent(level: "Warning"));
        await _store.InsertAsync(MakeEvent(level: "Warning"));
        await _store.InsertAsync(MakeEvent(level: "Error"));

        var stats = await _store.GetStatsAsync();
        Assert.Equal(3, stats.Total);
        Assert.Equal(2, stats.ByLevel["Warning"]);
        Assert.Equal(1, stats.ByLevel["Error"]);
    }

    [Fact]
    public async Task PurgeOldEvents_RemovesExpired()
    {
        var old = MakeEvent(message: "old");
        old.Timestamp = DateTime.UtcNow.AddDays(-10);
        var recent = MakeEvent(message: "recent");

        await _store.InsertBatchAsync([old, recent]);
        await _store.PurgeOldEventsAsync(5);

        var result = await _store.QueryAsync(new LogQuery());
        Assert.Equal(1, result.Total);
        Assert.Equal("recent", result.Items[0].Message);
    }
}
