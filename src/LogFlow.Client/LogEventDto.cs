namespace LogFlow.Client;

public class LogEventDto
{
    public string? Timestamp { get; set; }
    public string Level { get; set; } = "Information";
    public string Message { get; set; } = string.Empty;
    public string? MessageTemplate { get; set; }
    public Dictionary<string, object?>? Properties { get; set; }
    public List<string>? Tags { get; set; }
    public string? Source { get; set; }
}
