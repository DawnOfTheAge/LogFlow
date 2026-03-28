namespace LogFlow.Server.Core;

public class SearchResult
{
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public List<LogEvent> Items { get; set; } = [];
}
