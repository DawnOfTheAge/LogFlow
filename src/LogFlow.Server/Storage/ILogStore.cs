using LogFlow.Server.Core;

namespace LogFlow.Server.Storage;

public interface ILogStore
{
    Task InitializeAsync(CancellationToken ct = default);
    Task InsertAsync(LogEvent logEvent, CancellationToken ct = default);
    Task InsertBatchAsync(IEnumerable<LogEvent> events, CancellationToken ct = default);
    Task<SearchResult> QueryAsync(LogQuery query, CancellationToken ct = default);
    Task<IEnumerable<string>> GetTagsAsync(CancellationToken ct = default);
    Task<IEnumerable<string>> GetSourcesAsync(CancellationToken ct = default);
    Task<LogStatsDto> GetStatsAsync(CancellationToken ct = default);
    Task PurgeOldEventsAsync(int retentionDays, CancellationToken ct = default);
}
