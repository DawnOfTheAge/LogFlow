using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace LogFlow.Client;

public class LogFlowLoggerProvider : ILoggerProvider
{
    private readonly ConcurrentDictionary<string, LogFlowLogger> _loggers = new();
    private readonly BatchingQueue _queue;
    private readonly LogFlowOptions _options;

    public LogFlowLoggerProvider(BatchingQueue queue, LogFlowOptions options)
    {
        _queue = queue;
        _options = options;
    }

    public ILogger CreateLogger(string categoryName)
    {
        return _loggers.GetOrAdd(categoryName, name => new LogFlowLogger(name, _queue, _options));
    }

    public void Dispose()
    {
        _loggers.Clear();
    }
}
