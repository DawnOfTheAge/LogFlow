namespace LogFlow.Server.Core;

public class LogQuery
{
    public string? Q { get; set; }
    public string? Level { get; set; }
    public List<string>? Levels { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public List<string>? Tags { get; set; }
    public string? Source { get; set; }
    public string SortBy { get; set; } = "timestamp";
    public string SortDir { get; set; } = "desc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}
