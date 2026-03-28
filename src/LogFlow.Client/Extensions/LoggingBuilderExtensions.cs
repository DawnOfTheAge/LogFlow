using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LogFlow.Client.Extensions;

public static class LoggingBuilderExtensions
{
    public static ILoggingBuilder AddLogFlow(
        this ILoggingBuilder builder,
        Action<LogFlowOptions> configure)
    {
        var options = new LogFlowOptions();
        configure(options);

        builder.Services.AddSingleton(options);
        builder.Services.AddSingleton<LogFlowClient>();
        builder.Services.AddSingleton<BatchingQueue>();
        builder.Services.AddSingleton<ILoggerProvider, LogFlowLoggerProvider>();

        return builder;
    }
}
