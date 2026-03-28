using System.Net.Http.Json;
using System.Text.Json;

namespace LogFlow.Client;

public class LogFlowClient : IDisposable
{
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public LogFlowClient(LogFlowOptions options)
    {
        _http = new HttpClient
        {
            BaseAddress = new Uri(options.ServerUrl.TrimEnd('/') + "/")
        };

        if (!string.IsNullOrWhiteSpace(options.ApiKey))
            _http.DefaultRequestHeaders.Add("X-Api-Key", options.ApiKey);
    }

    public virtual async Task SendBatchAsync(IEnumerable<LogEventDto> events)
    {
        try
        {
            await _http.PostAsJsonAsync("api/logs/batch", events, JsonOptions);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[LogFlow] Failed to send batch: {ex.Message}");
        }
    }

    public void Dispose()
    {
        _http.Dispose();
    }
}
