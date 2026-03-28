using System.Threading.Channels;
using LogFlow.Server.Configuration;
using LogFlow.Server.Core;
using LogFlow.Server.Storage;
using LogFlow.Server.Streaming;

namespace LogFlow.Server.Pipeline;

public class IngestionPipeline : BackgroundService
{
    private readonly Channel<LogEvent> _channel;
    private readonly ILogStore _store;
    private readonly LogBroadcaster _broadcaster;
    private readonly int _maxBatchSize;
    private readonly ILogger<IngestionPipeline> _logger;

    public IngestionPipeline(
        ILogStore store,
        LogBroadcaster broadcaster,
        ServerOptions options,
        ILogger<IngestionPipeline> logger)
    {
        _store = store;
        _broadcaster = broadcaster;
        _maxBatchSize = options.MaxBatchSize;
        _logger = logger;

        _channel = Channel.CreateBounded<LogEvent>(new BoundedChannelOptions(10_000)
        {
            FullMode = BoundedChannelFullMode.DropOldest
        });
    }

    public ValueTask EnqueueAsync(LogEvent logEvent, CancellationToken ct = default)
    {
        return _channel.Writer.WriteAsync(logEvent, ct);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var batch = new List<LogEvent>(_maxBatchSize);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Wait for at least one event
                if (await _channel.Reader.WaitToReadAsync(stoppingToken))
                {
                    batch.Clear();

                    // Drain available events up to batch size, with a 200ms window
                    using var cts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                    cts.CancelAfter(TimeSpan.FromMilliseconds(200));

                    try
                    {
                        while (batch.Count < _maxBatchSize &&
                               _channel.Reader.TryRead(out var evt))
                        {
                            batch.Add(evt);
                        }

                        // If we haven't hit batch size, wait a bit more for stragglers
                        if (batch.Count < _maxBatchSize)
                        {
                            while (batch.Count < _maxBatchSize)
                            {
                                if (!await _channel.Reader.WaitToReadAsync(cts.Token))
                                    break;

                                while (batch.Count < _maxBatchSize &&
                                       _channel.Reader.TryRead(out var evt))
                                {
                                    batch.Add(evt);
                                }
                            }
                        }
                    }
                    catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
                    {
                        // 200ms timeout — flush what we have
                    }

                    if (batch.Count > 0)
                    {
                        await FlushAsync(batch, stoppingToken);
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ingestion pipeline");
            }
        }

        // Drain remaining on shutdown
        batch.Clear();
        while (_channel.Reader.TryRead(out var evt))
            batch.Add(evt);

        if (batch.Count > 0)
            await FlushAsync(batch, CancellationToken.None);
    }

    private async Task FlushAsync(List<LogEvent> batch, CancellationToken ct)
    {
        try
        {
            await _store.InsertBatchAsync(batch, ct);
            _broadcaster.Broadcast(batch);
            _logger.LogDebug("Flushed {Count} events to store", batch.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to flush {Count} events", batch.Count);
        }
    }
}
