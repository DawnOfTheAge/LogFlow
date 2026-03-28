using LogFlow.Server.Core;
using LogFlow.Server.Pipeline;
using LogFlow.Server.Storage;
using Microsoft.AspNetCore.Mvc;

namespace LogFlow.Server.Api;

[ApiController]
[Route("api/logs")]
public class LogsController : ControllerBase
{
    private readonly IngestionPipeline _pipeline;
    private readonly ILogStore _store;

    public LogsController(IngestionPipeline pipeline, ILogStore store)
    {
        _pipeline = pipeline;
        _store = store;
    }

    [HttpPost]
    public async Task<IActionResult> Ingest([FromBody] LogEvent logEvent)
    {
        if (string.IsNullOrWhiteSpace(logEvent.Id))
            logEvent.Id = Ulid.NewUlid().ToString();
        if (logEvent.Timestamp == default)
            logEvent.Timestamp = DateTime.UtcNow;

        await _pipeline.EnqueueAsync(logEvent);
        return Accepted();
    }

    [HttpPost("batch")]
    public async Task<IActionResult> IngestBatch([FromBody] List<LogEvent> events)
    {
        foreach (var logEvent in events)
        {
            if (string.IsNullOrWhiteSpace(logEvent.Id))
                logEvent.Id = Ulid.NewUlid().ToString();
            if (logEvent.Timestamp == default)
                logEvent.Timestamp = DateTime.UtcNow;

            await _pipeline.EnqueueAsync(logEvent);
        }

        return Accepted(new { count = events.Count });
    }

    [HttpGet]
    public async Task<ActionResult<SearchResult>> Query([FromQuery] LogQuery query)
    {
        var result = await _store.QueryAsync(query);
        return Ok(result);
    }

    [HttpGet("/api/tags")]
    public async Task<IActionResult> GetTags()
    {
        var tags = await _store.GetTagsAsync();
        return Ok(tags);
    }

    [HttpGet("/api/sources")]
    public async Task<IActionResult> GetSources()
    {
        var sources = await _store.GetSourcesAsync();
        return Ok(sources);
    }

    [HttpGet("/api/stats")]
    public async Task<IActionResult> GetStats()
    {
        var stats = await _store.GetStatsAsync();
        return Ok(stats);
    }
}
