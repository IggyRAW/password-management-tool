using PasswordManager.Services;

namespace PasswordManager.Tests;

public class FileAppLoggerTests : IDisposable
{
    private readonly string _logDirectory;

    public FileAppLoggerTests()
    {
        _logDirectory = Path.Combine(Path.GetTempPath(), $"PasswordManager-Logs-{Guid.NewGuid()}");
    }

    public void Dispose()
    {
        if (Directory.Exists(_logDirectory))
        {
            Directory.Delete(_logDirectory, recursive: true);
        }
    }

    [Fact]
    public void Write_CreatesDailyLogFileWithMessage()
    {
        using var logger = new FileAppLogger(_logDirectory);

        logger.Information("Application started");

        var logFile = Path.Combine(_logDirectory, FileAppLogger.GetLogFileName(DateTime.Now.Date));
        Assert.True(File.Exists(logFile));
        var content = File.ReadAllText(logFile);
        Assert.Contains("[INF] Application started", content);
    }

    [Fact]
    public void Error_IncludesExceptionDetails()
    {
        using var logger = new FileAppLogger(_logDirectory);
        var exception = new InvalidOperationException("test failure");

        logger.Error("Operation failed", exception);

        var logFile = Path.Combine(_logDirectory, FileAppLogger.GetLogFileName(DateTime.Now.Date));
        var content = File.ReadAllText(logFile);
        Assert.Contains("[ERR] Operation failed", content);
        Assert.Contains("InvalidOperationException: test failure", content);
    }

    [Fact]
    public void CleanupOldLogs_DeletesFilesOlderThanRetentionDays()
    {
        Directory.CreateDirectory(_logDirectory);
        var oldLog = Path.Combine(_logDirectory, FileAppLogger.GetLogFileName(DateTime.UtcNow.Date.AddDays(-10)));
        File.WriteAllText(oldLog, "old log");
        File.SetLastWriteTimeUtc(oldLog, DateTime.UtcNow.AddDays(-10));

        using var logger = new FileAppLogger(_logDirectory, retentionDays: 7);

        Assert.False(File.Exists(oldLog));
    }

    [Fact]
    public void CleanupOldLogs_KeepsRecentFiles()
    {
        Directory.CreateDirectory(_logDirectory);
        var recentLog = Path.Combine(_logDirectory, FileAppLogger.GetLogFileName(DateTime.UtcNow.Date.AddDays(-2)));
        File.WriteAllText(recentLog, "recent log");
        File.SetLastWriteTimeUtc(recentLog, DateTime.UtcNow.AddDays(-2));

        using var logger = new FileAppLogger(_logDirectory, retentionDays: 7);

        Assert.True(File.Exists(recentLog));
    }

    [Fact]
    public void Constructor_WithInvalidRetentionDays_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FileAppLogger(_logDirectory, retentionDays: 0));
    }
}
