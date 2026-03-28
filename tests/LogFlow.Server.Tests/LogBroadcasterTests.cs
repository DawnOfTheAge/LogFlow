using LogFlow.Server.Core;
using LogFlow.Server.Streaming;

namespace LogFlow.Server.Tests;

public class LogBroadcasterTests
{
    private readonly LogBroadcaster _broadcaster = new();

    [Fact]
    public async Task Subscribe_ReceivesBroadcastedEvents()
    {
        var clientId = "test-client";
        var filter = new StreamFilter();
        var stream = _broadcaster.Subscribe(clientId, filter);

        var events = new List<LogEvent>
        {
            new() { Message = "event1", Level = "Information" },
            new() { Message = "event2", Level = "Warning" }
        };

        _broadcaster.Broadcast(events);
        _broadcaster.Unsubscribe(clientId);

        var received = new List<LogEvent>();
        await foreach (var evt in stream)
        {
            received.Add(evt);
        }

        Assert.Equal(2, received.Count);
        Assert.Equal("event1", received[0].Message);
        Assert.Equal("event2", received[1].Message);
    }

    [Fact]
    public async Task Subscribe_FiltersbyMinLevel()
    {
        var clientId = "level-client";
        var filter = new StreamFilter { Level = "Warning" };
        var stream = _broadcaster.Subscribe(clientId, filter);

        _broadcaster.Broadcast([
            new LogEvent { Message = "debug", Level = "Debug" },
            new LogEvent { Message = "warning", Level = "Warning" },
            new LogEvent { Message = "error", Level = "Error" },
        ]);
        _broadcaster.Unsubscribe(clientId);

        var received = new List<LogEvent>();
        await foreach (var evt in stream)
        {
            received.Add(evt);
        }

        Assert.Equal(2, received.Count);
        Assert.Equal("warning", received[0].Message);
        Assert.Equal("error", received[1].Message);
    }

    [Fact]
    public async Task Subscribe_FiltersByTags()
    {
        var clientId = "tag-client";
        var filter = new StreamFilter { Tags = ["auth"] };
        var stream = _broadcaster.Subscribe(clientId, filter);

        _broadcaster.Broadcast([
            new LogEvent { Message = "with-tag", Level = "Information", Tags = ["auth"] },
            new LogEvent { Message = "no-tag", Level = "Information" },
            new LogEvent { Message = "other-tag", Level = "Information", Tags = ["perf"] },
        ]);
        _broadcaster.Unsubscribe(clientId);

        var received = new List<LogEvent>();
        await foreach (var evt in stream)
        {
            received.Add(evt);
        }

        Assert.Single(received);
        Assert.Equal("with-tag", received[0].Message);
    }

    [Fact]
    public async Task Subscribe_FiltersBySource()
    {
        var clientId = "source-client";
        var filter = new StreamFilter { Source = "Auth" };
        var stream = _broadcaster.Subscribe(clientId, filter);

        _broadcaster.Broadcast([
            new LogEvent { Message = "match", Level = "Information", Source = "MyApp.AuthService" },
            new LogEvent { Message = "no-match", Level = "Information", Source = "MyApp.Orders" },
        ]);
        _broadcaster.Unsubscribe(clientId);

        var received = new List<LogEvent>();
        await foreach (var evt in stream)
        {
            received.Add(evt);
        }

        Assert.Single(received);
        Assert.Equal("match", received[0].Message);
    }

    [Fact]
    public void Unsubscribe_RemovesClient()
    {
        var clientId = "remove-me";
        _broadcaster.Subscribe(clientId, new StreamFilter());
        _broadcaster.Unsubscribe(clientId);

        // Should not throw when broadcasting with no clients
        _broadcaster.Broadcast([new LogEvent { Message = "no one listening" }]);
    }
}
