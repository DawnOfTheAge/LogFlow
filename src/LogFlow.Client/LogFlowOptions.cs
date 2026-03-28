using Microsoft.Extensions.Logging;

namespace LogFlow.Client;

public class LogFlowOptions
{
    public string ServerUrl { get; set; } = "http://localhost:5341";
    public string? ApiKey { get; set; }
    public int BatchSize { get; set; } = 100;
    public TimeSpan FlushInterval { get; set; } = TimeSpan.FromSeconds(2);
    public string? DefaultSource { get; set; }
    public LogLevel MinimumLevel { get; set; } = LogLevel.Information;
}
