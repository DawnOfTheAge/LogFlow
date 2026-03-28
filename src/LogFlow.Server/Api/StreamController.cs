using System.Text.Json;
using LogFlow.Server.Streaming;
using Microsoft.AspNetCore.Mvc;

namespace LogFlow.Server.Api;

[ApiController]
public class StreamController : ControllerBase
{
    private readonly LogBroadcaster _broadcaster;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public StreamController(LogBroadcaster broadcaster)
    {
        _broadcaster = broadcaster;
    }

    [HttpGet("/api/stream")]
    public async Task StreamLogs(
        [FromQuery] string? level,
        [FromQuery] string? tags,
        [FromQuery] string? source,
        CancellationToken ct)
    {
        Response.Headers["Content-Type"] = "text/event-stream";
        Response.Headers["Cache-Control"] = "no-cache";
        Response.Headers["X-Accel-Buffering"] = "no";

        var filter = new StreamFilter
        {
            Level = level,
            Tags = !string.IsNullOrWhiteSpace(tags)
                ? tags.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList()
                : null,
            Source = source
        };

        var clientId = Guid.NewGuid().ToString();
        try
        {
            await foreach (var logEvent in _broadcaster.Subscribe(clientId, filter).WithCancellation(ct))
            {
                var json = JsonSerializer.Serialize(logEvent, JsonOptions);
                await Response.WriteAsync($"data: {json}\n\n", ct);
                await Response.Body.FlushAsync(ct);
            }
        }
        catch (OperationCanceledException)
        {
            // Client disconnected
        }
        finally
        {
            _broadcaster.Unsubscribe(clientId);
        }
    }
}
