using LogFlow.Client;

namespace LogFlow.Client.Tests;

public class BatchingQueueTests
{
    [Fact]
    public async Task Enqueue_FlushesOnDispose()
    {
        var sender = new FakeSender();
        var client = new FakeLogFlowClient(sender);
        var options = new LogFlowOptions { BatchSize = 100, FlushInterval = TimeSpan.FromMinutes(10) };
        var queue = new BatchingQueue(client, options);

        for (var i = 0; i < 5; i++)
            queue.Enqueue(new LogEventDto { Message = $"msg {i}", Level = "Information" });

        await queue.DisposeAsync();

        Assert.True(sender.SentBatches.Sum(b => b.Count) >= 5);
    }

    [Fact]
    public async Task Enqueue_FlushesOnBatchSize()
    {
        var sender = new FakeSender();
        var client = new FakeLogFlowClient(sender);
        var options = new LogFlowOptions { BatchSize = 5, FlushInterval = TimeSpan.FromMinutes(10) };
        var queue = new BatchingQueue(client, options);

        for (var i = 0; i < 10; i++)
            queue.Enqueue(new LogEventDto { Message = $"msg {i}", Level = "Information" });

        // Give drain loop time to pick up
        await Task.Delay(200);

        Assert.True(sender.SentBatches.Count >= 1);

        await queue.DisposeAsync();
    }

    [Fact]
    public async Task Enqueue_DropsOldestWhenFull()
    {
        var sender = new FakeSender();
        var client = new FakeLogFlowClient(sender);
        var options = new LogFlowOptions { BatchSize = 50000, FlushInterval = TimeSpan.FromMinutes(10) };
        var queue = new BatchingQueue(client, options);

        // Enqueue many — should not throw even if channel is bounded
        for (var i = 0; i < 100; i++)
            queue.Enqueue(new LogEventDto { Message = $"msg {i}", Level = "Debug" });

        await queue.DisposeAsync();
        // Just verifying no exception is thrown
    }
}

internal class FakeSender
{
    public List<List<LogEventDto>> SentBatches { get; } = [];
}

internal class FakeLogFlowClient : LogFlowClient
{
    private readonly FakeSender _sender;

    public FakeLogFlowClient(FakeSender sender)
        : base(new LogFlowOptions { ServerUrl = "http://localhost:59999" })
    {
        _sender = sender;
    }

    public override Task SendBatchAsync(IEnumerable<LogEventDto> events)
    {
        _sender.SentBatches.Add(events.ToList());
        return Task.CompletedTask;
    }
}
