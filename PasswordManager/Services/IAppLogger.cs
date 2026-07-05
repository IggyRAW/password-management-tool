namespace PasswordManager.Services;

public interface IAppLogger
{
    void Debug(string message);

    void Information(string message);

    void Warning(string message);

    void Error(string message, Exception? exception = null);
}
