using System.Collections.Concurrent;
using System.Threading.Channels;
using LogFlow.Server.Core;

namespace LogFlow.Server.Streaming;

public class StreamFilter
{
    public string? Level { get; set; }
    public List<string>? Tags { get; set; }
    public string? Source { get; set; }
}

public class LogBroadcaster
{
    private readonly ConcurrentDictionary<string, (ChannelWriter<LogEvent> Writer, StreamFilter Filter)> _clients = new();

    public IAsyncEnumerable<LogEvent> Subscribe(string clientId, StreamFilter filter)
    {
        var channel = Channel.CreateBounded<LogEvent>(new BoundedChannelOptions(1000)
        {
            FullMode = BoundedChannelFullMode.DropOldest
        });
        _clients[clientId] = (channel.Writer, filter);
        return channel.Reader.ReadAllAsync();
    }

    public void Unsubscribe(string clientId)
    {
        if (_clients.TryRemove(clientId, out var entry))
        {
            entry.Writer.TryComplete();
        }
    }

    public void Broadcast(IEnumerable<LogEvent> events)
    {
        var eventList = events.ToList();
        foreach (var (clientId, (writer, filter)) in _clients)
        {
            foreach (var evt in eventList)
            {
                if (!MatchesFilter(evt, filter)) continue;
                if (!writer.TryWrite(evt))
                {
                    // Channel full / completed — remove dead client
                    Unsubscribe(clientId);
                    break;
                }
            }
        }
    }

    private static bool MatchesFilter(LogEvent evt, StreamFilter filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.Level))
        {
            if (LogEvent.LevelToOrdinal(evt.Level) < LogEvent.LevelToOrdinal(filter.Level))
                return false;
        }

        if (filter.Tags is { Count: > 0 })
        {
            if (evt.Tags == null || !filter.Tags.Any(t => evt.Tags.Contains(t)))
                return false;
        }

        if (!string.IsNullOrWhiteSpace(filter.Source))
        {
            if (evt.Source == null || !evt.Source.Contains(filter.Source, StringComparison.OrdinalIgnoreCase))
                return false;
        }

        return true;
    }
}
