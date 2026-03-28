using System.Text.Json;
using LogFlow.Server.Configuration;
using LogFlow.Server.Pipeline;
using LogFlow.Server.Storage;
using LogFlow.Server.Streaming;

var builder = WebApplication.CreateBuilder(args);

// Bind config
var cfg = builder.Configuration.GetSection("LogFlow").Get<ServerOptions>() ?? new ServerOptions();
builder.Services.AddSingleton(cfg);

// Services
builder.Services.AddSingleton<ILogStore, SqliteLogStore>();
builder.Services.AddSingleton<LogBroadcaster>();
builder.Services.AddSingleton<IngestionPipeline>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<IngestionPipeline>());

builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    });

if (cfg.EnableCors)
{
    builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
        p.WithOrigins(cfg.CorsOrigins)
         .AllowAnyMethod()
         .AllowAnyHeader()));
}

// Listen on configured host:port
builder.WebHost.UseUrls($"http://{cfg.Host}:{cfg.Port}");

var app = builder.Build();

// Initialize DB
var store = app.Services.GetRequiredService<ILogStore>();
await store.InitializeAsync();

// Middleware
if (cfg.EnableCors) app.UseCors();

// API key middleware
if (!string.IsNullOrWhiteSpace(cfg.ApiKey))
{
    app.Use(async (context, next) =>
    {
        var path = context.Request.Path.Value ?? "";

        // Only enforce on API endpoints, not static files
        if (path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase))
        {
            // Allow SSE stream without key check for browser EventSource (no custom headers)
            if (!path.Equals("/api/stream", StringComparison.OrdinalIgnoreCase))
            {
                var apiKey = context.Request.Headers["X-Api-Key"].FirstOrDefault();
                if (apiKey != cfg.ApiKey)
                {
                    context.Response.StatusCode = 401;
                    await context.Response.WriteAsJsonAsync(new { error = "Invalid or missing API key" });
                    return;
                }
            }
        }

        await next();
    });
}

app.UseStaticFiles();
app.MapControllers();
app.MapFallbackToFile("index.html");

// Retention background timer
var retentionTimer = new Timer(async _ =>
{
    try
    {
        await store.PurgeOldEventsAsync(cfg.RetentionDays);
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Retention purge failed");
    }
}, null, TimeSpan.FromMinutes(1), TimeSpan.FromHours(24));

app.Lifetime.ApplicationStopping.Register(() => retentionTimer.Dispose());

app.Run();
