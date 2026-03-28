using Microsoft.Extensions.Logging;

namespace LogFlow.Client;

public class LogFlowLogger : ILogger
{
    private readonly string _categoryName;
    private readonly BatchingQueue _queue;
    private readonly LogFlowOptions _options;

    public LogFlowLogger(string categoryName, BatchingQueue queue, LogFlowOptions options)
    {
        _categoryName = categoryName;
        _queue = queue;
        _options = options;
    }

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => logLevel >= _options.MinimumLevel;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel)) return;

        var message = formatter(state, exception);
        if (exception != null)
            message += $"\n{exception}";

        var properties = new Dictionary<string, object?>();

        if (state is IReadOnlyList<KeyValuePair<string, object?>> stateProps)
        {
            foreach (var kvp in stateProps)
            {
                if (kvp.Key != "{OriginalFormat}")
                    properties[kvp.Key] = kvp.Value;
            }
        }

        if (eventId.Id != 0)
            properties["EventId"] = eventId.Id;
        if (!string.IsNullOrEmpty(eventId.Name))
            properties["EventName"] = eventId.Name;

        string? messageTemplate = null;
        if (state is IReadOnlyList<KeyValuePair<string, object?>> templateState)
        {
            var original = templateState.FirstOrDefault(k => k.Key == "{OriginalFormat}");
            if (original.Value is string tpl)
                messageTemplate = tpl;
        }

        var dto = new LogEventDto
        {
            Timestamp = DateTime.UtcNow.ToString("o"),
            Level = MapLevel(logLevel),
            Message = message,
            MessageTemplate = messageTemplate,
            Properties = properties.Count > 0 ? properties : null,
            Source = _options.DefaultSource ?? _categoryName
        };

        _queue.Enqueue(dto);
    }

    private static string MapLevel(LogLevel logLevel) => logLevel switch
    {
        LogLevel.Trace       => "Trace",
        LogLevel.Debug       => "Debug",
        LogLevel.Information => "Information",
        LogLevel.Warning     => "Warning",
        LogLevel.Error       => "Error",
        LogLevel.Critical    => "Fatal",
        _                    => "Information"
    };
}
