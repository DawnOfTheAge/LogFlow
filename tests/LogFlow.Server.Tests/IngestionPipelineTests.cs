using LogFlow.Server.Configuration;
using LogFlow.Server.Core;
using LogFlow.Server.Pipeline;
using LogFlow.Server.Storage;
using LogFlow.Server.Streaming;
using Microsoft.Extensions.Logging.Abstractions;

namespace LogFlow.Server.Tests;

public class IngestionPipelineTests : IAsyncLifetime
{
    private readonly string _dbPath;
    private readonly SqliteLogStore _store;
    private readonly LogBroadcaster _broadcaster;
    private readonly IngestionPipeline _pipeline;

    public IngestionPipelineTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"logflow_test_{Guid.NewGuid()}.db");
        _store = new SqliteLogStore(new ServerOptions { DatabasePath = _dbPath });
        _broadcaster = new LogBroadcaster();
        _pipeline = new IngestionPipeline(
            _store, _broadcaster,
            new ServerOptions { MaxBatchSize = 10 },
            NullLogger<IngestionPipeline>.Instance);
    }

    public async Task InitializeAsync()
    {
        await _store.InitializeAsync();
        // Start the pipeline background service
        _ = _pipeline.StartAsync(CancellationToken.None);
    }

    public async Task DisposeAsync()
    {
        await _pipeline.StopAsync(CancellationToken.None);
        try { File.Delete(_dbPath); } catch { }
        try { File.Delete(_dbPath + "-wal"); } catch { }
        try { File.Delete(_dbPath + "-shm"); } catch { }
    }

    [Fact]
    public async Task Enqueue_EventsFlushedToStore()
    {
        for (var i = 0; i < 5; i++)
        {
            await _pipeline.EnqueueAsync(new LogEvent
            {
                Message = $"pipeline test {i}",
                Level = "Information"
            });
        }

        // Wait for pipeline to flush
        await Task.Delay(500);

        var result = await _store.QueryAsync(new LogQuery { PageSize = 100 });
        Assert.Equal(5, result.Total);
    }

    [Fact]
    public async Task Enqueue_BatchFlushesWhenSizeReached()
    {
        // Enqueue enough to trigger batch (MaxBatchSize = 10)
        for (var i = 0; i < 15; i++)
        {
            await _pipeline.EnqueueAsync(new LogEvent
            {
                Message = $"batch test {i}",
                Level = "Debug"
            });
        }

        await Task.Delay(500);

        var result = await _store.QueryAsync(new LogQuery { PageSize = 100 });
        Assert.Equal(15, result.Total);
    }
}
