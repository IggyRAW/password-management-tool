using System.IO;
using System.Text;

namespace PasswordManager.Services;

public sealed class FileAppLogger : IAppLogger, IDisposable
{
    public const int DefaultRetentionDays = 7;
    private const string LogFilePrefix = "password-manager-";
    private const string LogFileSuffix = ".log";

    private readonly string _logDirectory;
    private readonly int _retentionDays;
    private readonly object _writeLock = new();

    public FileAppLogger(string? logDirectory = null, int retentionDays = DefaultRetentionDays)
    {
        if (retentionDays < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(retentionDays), "Retention days must be at least 1.");
        }

        _logDirectory = logDirectory ?? Path.Combine(Path.GetTempPath(), "PasswordManager", "Logs");
        _retentionDays = retentionDays;
        Directory.CreateDirectory(_logDirectory);
        CleanupOldLogs();
    }

    public string LogDirectory => _logDirectory;

    public void Debug(string message) => Write(LogLevel.Debug, message);

    public void Information(string message) => Write(LogLevel.Information, message);

    public void Warning(string message) => Write(LogLevel.Warning, message);

    public void Error(string message, Exception? exception = null) => Write(LogLevel.Error, message, exception);

    public void CleanupOldLogs()
    {
        if (!Directory.Exists(_logDirectory))
        {
            return;
        }

        var cutoff = DateTime.UtcNow.Date.AddDays(-_retentionDays);

        foreach (var file in Directory.EnumerateFiles(_logDirectory, $"{LogFilePrefix}*{LogFileSuffix}"))
        {
            try
            {
                if (File.GetLastWriteTimeUtc(file).Date < cutoff)
                {
                    File.Delete(file);
                }
            }
            catch (Exception ex)
            {
                WriteToFallback($"Failed to delete old log file '{file}': {ex.Message}");
            }
        }
    }

    public void Dispose()
    {
        // File handles are opened per write; nothing to dispose.
    }

    internal static string FormatLine(DateTime timestamp, LogLevel level, string message, Exception? exception = null)
    {
        var builder = new StringBuilder();
        builder.Append(timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff"));
        builder.Append(" [");
        builder.Append(level switch
        {
            LogLevel.Debug => "DBG",
            LogLevel.Information => "INF",
            LogLevel.Warning => "WRN",
            LogLevel.Error => "ERR",
            _ => "???"
        });
        builder.Append("] ");
        builder.Append(message);

        if (exception is not null)
        {
            builder.AppendLine();
            builder.Append(exception);
        }

        return builder.ToString();
    }

    public static string GetLogFileName(DateTime date) =>
        $"{LogFilePrefix}{date:yyyy-MM-dd}{LogFileSuffix}";

    private void Write(LogLevel level, string message, Exception? exception = null)
    {
        var line = FormatLine(DateTime.Now, level, message, exception);

        lock (_writeLock)
        {
            try
            {
                var logFilePath = Path.Combine(_logDirectory, GetLogFileName(DateTime.Now.Date));
                File.AppendAllText(logFilePath, line + Environment.NewLine, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                WriteToFallback($"Failed to write log entry: {ex.Message}{Environment.NewLine}{line}");
            }
        }
    }

    private static void WriteToFallback(string message)
    {
        try
        {
            var fallbackPath = Path.Combine(Path.GetTempPath(), "PasswordManager", "log-write-fallback.log");
            Directory.CreateDirectory(Path.GetDirectoryName(fallbackPath)!);
            File.AppendAllText(fallbackPath, $"{DateTime.Now:O} {message}{Environment.NewLine}", Encoding.UTF8);
        }
        catch
        {
            // Last resort: avoid crashing the app because logging failed.
        }
    }
}
