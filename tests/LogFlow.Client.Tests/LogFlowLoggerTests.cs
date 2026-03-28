using LogFlow.Client;
using Microsoft.Extensions.Logging;

namespace LogFlow.Client.Tests;

public class LogFlowLoggerTests : IAsyncLifetime
{
    private readonly CapturingQueue _queue;
    private readonly LogFlowLogger _logger;

    public LogFlowLoggerTests()
    {
        var options = new LogFlowOptions
        {
            ServerUrl = "http://localhost:59999",
            MinimumLevel = LogLevel.Debug,
            BatchSize = 10000,
            FlushInterval = TimeSpan.FromMinutes(10)
        };
        var client = new LogFlowClient(options);
        _queue = new CapturingQueue(client, options);
        _logger = new LogFlowLogger("TestCategory", _queue, options);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await _queue.DisposeAsync();
    }

    [Fact]
    public void Log_MapsInformationLevel()
    {
        _logger.LogInformation("test message");

        Assert.Single(_queue.Captured);
        Assert.Equal("Information", _queue.Captured[0].Level);
    }

    [Fact]
    public void Log_MapsCriticalToFatal()
    {
        _logger.LogCritical("critical error");

        Assert.Single(_queue.Captured);
        Assert.Equal("Fatal", _queue.Captured[0].Level);
    }

    [Fact]
    public void Log_UsesCategory_AsSource_WhenNoDefault()
    {
        _logger.LogInformation("test");

        Assert.Equal("TestCategory", _queue.Captured[0].Source);
    }

    [Fact]
    public void Log_UsesDefaultSource_WhenSet()
    {
        var options = new LogFlowOptions
        {
            ServerUrl = "http://localhost:59999",
            DefaultSource = "MyApp",
            BatchSize = 10000,
            FlushInterval = TimeSpan.FromMinutes(10)
        };
        var client = new LogFlowClient(options);
        using var queue = new CapturingQueue(client, options);
        var logger = new LogFlowLogger("TestCategory", queue, options);

        logger.LogInformation("test");

        Assert.Equal("MyApp", queue.Captured.Last().Source);
    }

    [Fact]
    public void Log_IncludesExceptionInMessage()
    {
        var ex = new InvalidOperationException("boom");
        _logger.LogError(ex, "Something failed");

        Assert.Contains("boom", _queue.Captured[0].Message);
        Assert.Contains("Something failed", _queue.Captured[0].Message);
    }

    [Fact]
    public void IsEnabled_RespectsMinimumLevel()
    {
        Assert.True(_logger.IsEnabled(LogLevel.Debug));
        Assert.True(_logger.IsEnabled(LogLevel.Information));
        Assert.False(_logger.IsEnabled(LogLevel.Trace));
    }

    [Fact]
    public void Log_SkipsWhenBelowMinimumLevel()
    {
        _logger.LogTrace("should be skipped");

        Assert.Empty(_queue.Captured);
    }

    [Fact]
    public void Log_SetsTimestamp()
    {
        _logger.LogInformation("test");

        Assert.NotNull(_queue.Captured[0].Timestamp);
        Assert.True(DateTime.TryParse(_queue.Captured[0].Timestamp, out _));
    }
}

internal class CapturingQueue : BatchingQueue, IDisposable
{
    public List<LogEventDto> Captured { get; } = [];

    public CapturingQueue(LogFlowClient client, LogFlowOptions options)
        : base(client, options)
    {
    }

    public override void Enqueue(LogEventDto dto)
    {
        Captured.Add(dto);
        // Don't call base — skip actual channel write for test isolation
    }

    public void Dispose()
    {
        DisposeAsync().AsTask().GetAwaiter().GetResult();
    }
}
