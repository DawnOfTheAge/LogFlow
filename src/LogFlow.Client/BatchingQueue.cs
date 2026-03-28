using System.Threading.Channels;

namespace LogFlow.Client;

public class BatchingQueue : IAsyncDisposable
{
    private readonly Channel<LogEventDto> _channel;
    private readonly LogFlowClient _client;
    private readonly int _batchSize;
    private readonly Timer _flushTimer;
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _drainTask;

    public BatchingQueue(LogFlowClient client, LogFlowOptions options)
    {
        _client = client;
        _batchSize = options.BatchSize;

        _channel = Channel.CreateBounded<LogEventDto>(new BoundedChannelOptions(50_000)
        {
            FullMode = BoundedChannelFullMode.DropOldest
        });

        _flushTimer = new Timer(_ => TriggerFlush(), null, options.FlushInterval, options.FlushInterval);
        _drainTask = Task.Run(DrainLoopAsync);
    }

    public virtual void Enqueue(LogEventDto dto)
    {
        _channel.Writer.TryWrite(dto);
    }

    private void TriggerFlush()
    {
        // Posting a null-like signal isn't needed; the drain loop checks periodically.
        // Instead we just let the drain loop pick up what's available.
    }

    private async Task DrainLoopAsync()
    {
        var batch = new List<LogEventDto>(_batchSize);

        while (!_cts.IsCancellationRequested)
        {
            try
            {
                if (await _channel.Reader.WaitToReadAsync(_cts.Token))
                {
                    batch.Clear();
                    while (batch.Count < _batchSize && _channel.Reader.TryRead(out var item))
                        batch.Add(item);

                    if (batch.Count > 0)
                        await _client.SendBatchAsync(batch);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[LogFlow] Drain error: {ex.Message}");
            }
        }

        // Flush remaining
        batch.Clear();
        while (_channel.Reader.TryRead(out var item))
            batch.Add(item);
        if (batch.Count > 0)
            await _client.SendBatchAsync(batch);
    }

    public async ValueTask DisposeAsync()
    {
        _cts.Cancel();
        _channel.Writer.TryComplete();
        await _flushTimer.DisposeAsync();
        await _drainTask;
        _cts.Dispose();
    }
}
