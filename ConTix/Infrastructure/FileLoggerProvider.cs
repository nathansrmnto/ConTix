using System.Collections.Concurrent;

namespace ConTix.Infrastructure;

public sealed class FileLoggerProvider : ILoggerProvider
{
    private readonly string logDirectory;
    private readonly int retentionDays;
    private readonly ConcurrentDictionary<string, FileLogger> loggers = new();
    private readonly object sync = new();

    public FileLoggerProvider(string logDirectory, int retentionDays = 14)
    {
        this.logDirectory = logDirectory;
        this.retentionDays = retentionDays;
        Directory.CreateDirectory(logDirectory);
        RemoveExpiredLogs();
    }

    public ILogger CreateLogger(string categoryName)
    {
        return loggers.GetOrAdd(categoryName, name => new FileLogger(name, WriteLine));
    }

    public void Dispose()
    {
    }

    private void WriteLine(string line)
    {
        var path = Path.Combine(logDirectory, $"ConTix-{DateTime.UtcNow:yyyy-MM-dd}.log");
        lock (sync)
        {
            try
            {
                File.AppendAllText(path, line + Environment.NewLine);
            }
            catch (IOException exception)
            {
                Console.Error.WriteLine($"Could not write ConTix log file '{path}': {exception.Message}");
            }
            catch (UnauthorizedAccessException exception)
            {
                Console.Error.WriteLine($"Could not write ConTix log file '{path}': {exception.Message}");
            }
        }
    }

    private void RemoveExpiredLogs()
    {
        var cutoff = DateTime.UtcNow.AddDays(-retentionDays);
        foreach (var path in Directory.GetFiles(logDirectory, "ConTix-*.log"))
        {
            if (File.GetLastWriteTimeUtc(path) < cutoff)
            {
                File.Delete(path);
            }
        }
    }

    private sealed class FileLogger(string categoryName, Action<string> writeLine) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            return EmptyScope.Instance;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return logLevel != LogLevel.None;
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            var message = formatter(state, exception);
            var line = $"{DateTime.UtcNow:O} [{logLevel}] {categoryName}: {message}";
            if (exception is not null)
            {
                line += Environment.NewLine + exception;
            }

            writeLine(line);
        }
    }

    private sealed class EmptyScope : IDisposable
    {
        public static readonly EmptyScope Instance = new();

        public void Dispose()
        {
        }
    }
}
