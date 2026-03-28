namespace LogFlow.Server.Core;

public class LogEvent
{
    public string Id { get; set; } = Ulid.NewUlid().ToString();
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string Level { get; set; } = "Information";
    public int LevelOrdinal => LevelToOrdinal(Level);
    public string Message { get; set; } = string.Empty;
    public string? MessageTemplate { get; set; }
    public Dictionary<string, object?>? Properties { get; set; }
    public List<string>? Tags { get; set; }
    public string? Source { get; set; }

    public static int LevelToOrdinal(string level) => level switch
    {
        "Trace"       => 0,
        "Debug"       => 1,
        "Information" => 2,
        "Warning"     => 3,
        "Error"       => 4,
        "Fatal"       => 5,
        _             => 2
    };
}
