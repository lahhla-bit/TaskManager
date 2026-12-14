using System.IO;
using Serilog;
using Serilog.Events;

namespace TaskManager.API.Extensions
{
    public static class LoggingExtensions
    {
        private const string ConsoleTemplate =
            "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff} {Level:u3}] {Message:j}{NewLine}{Exception}";

        private const string FileTemplate =
            "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff} {Level:u3}] {Message:lj}{NewLine}{Exception}";

        public static LoggerConfiguration ConfigureLogging(this LoggerConfiguration config)
        {
            Directory.CreateDirectory("logs");

            return config
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
                .Enrich.FromLogContext()
                .WriteTo.Console(outputTemplate: ConsoleTemplate)
                .WriteTo.File(
                    "logs/taskmanager-.txt",
                    restrictedToMinimumLevel: LogEventLevel.Error,
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 7,
                    outputTemplate: FileTemplate);
        }
    }
}
