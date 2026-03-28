namespace LogFlow.Server.Configuration;

public class ServerOptions
{
    public string Host { get; set; } = "0.0.0.0";
    public int Port { get; set; } = 5341;
    public string? ApiKey { get; set; }
    public string DatabasePath { get; set; } = "logflow.db";
    public int RetentionDays { get; set; } = 30;
    public int MaxBatchSize { get; set; } = 1000;
    public bool EnableCors { get; set; } = true;
    public string[] CorsOrigins { get; set; } = ["*"];
}
