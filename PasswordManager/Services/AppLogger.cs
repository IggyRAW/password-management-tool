namespace PasswordManager.Services;

public static class AppLogger
{
    private static IAppLogger _current = NullAppLogger.Instance;

    public static IAppLogger Current => _current;

    public static void Configure(IAppLogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _current = logger;
    }

    private sealed class NullAppLogger : IAppLogger
    {
        public static NullAppLogger Instance { get; } = new();

        public void Debug(string message)
        {
        }

        public void Information(string message)
        {
        }

        public void Warning(string message)
        {
        }

        public void Error(string message, Exception? exception = null)
        {
        }
    }
}
