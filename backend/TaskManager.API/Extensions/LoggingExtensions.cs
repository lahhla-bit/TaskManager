using System.IO;
using Serilog;
using Serilog.Events;

namespace TaskManager.API.Extensions
{
    public static class LoggingExtensions
    {
        public static LoggerConfiguration ConfigureErrorFileLogger(this LoggerConfiguration config)
        {
            Directory.CreateDirectory("logs");

            return config
                .MinimumLevel.Error()
                .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Error)
                .Enrich.FromLogContext()
                .WriteTo.File(
                    "logs/taskmanager-.txt",
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 7,
                    outputTemplate:
                        "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff} {Level:u3}] {Message:lj}{NewLine}{Exception}");
        }
    }
}
