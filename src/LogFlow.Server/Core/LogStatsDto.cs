namespace LogFlow.Server.Core;

public class LogStatsDto
{
    public long Total { get; set; }
    public Dictionary<string, long> ByLevel { get; set; } = new();
    public Dictionary<string, long> BySource { get; set; } = new();
    public double RecentRate { get; set; }
}
