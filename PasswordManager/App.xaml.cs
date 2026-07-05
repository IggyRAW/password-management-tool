using System.Windows;
using PasswordManager.Services;
using PasswordManager.ViewModels;
using PasswordManager.Views;

namespace PasswordManager;

public partial class App : Application
{
    private ICryptoService _cryptoService = null!;
    private IDatabaseService _databaseService = null!;
    private ISessionService _sessionService = null!;
    private IMasterPasswordStorageService _masterPasswordStorage = null!;
    private FileAppLogger? _fileLogger;

    private async void OnStartup(object sender, StartupEventArgs e)
    {
        ConfigureLogging();
        RegisterGlobalExceptionHandlers();

        AppLogger.Current.Information("Application starting");

        try
        {
            _cryptoService = new CryptoService();
            _databaseService = new DatabaseService();
            await _databaseService.InitializeAsync();
            _sessionService = new SessionService(_cryptoService, _databaseService);
            _masterPasswordStorage = new MasterPasswordStorageService();

            var mainWindow = new MainWindow(_sessionService, _masterPasswordStorage);
            mainWindow.Show();

            AppLogger.Current.Information("Application started");
        }
        catch (Exception ex)
        {
            AppLogger.Current.Error("Application startup failed", ex);
            throw;
        }

        Exit += (_, _) =>
        {
            _sessionService.Logout();
            AppLogger.Current.Information("Application exiting");
        };
    }

    private void ConfigureLogging()
    {
        _fileLogger = new FileAppLogger();
        AppLogger.Configure(_fileLogger);
        AppLogger.Current.Information($"Logging initialized. Directory: {_fileLogger.LogDirectory}, retention: {FileAppLogger.DefaultRetentionDays} days");
    }

    private void RegisterGlobalExceptionHandlers()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception)
            {
                AppLogger.Current.Error("Unhandled application exception", exception);
            }
            else
            {
                AppLogger.Current.Error($"Unhandled application exception: {args.ExceptionObject}");
            }
        };

        DispatcherUnhandledException += (_, args) =>
        {
            AppLogger.Current.Error("Unhandled UI thread exception", args.Exception);
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            AppLogger.Current.Error("Unobserved task exception", args.Exception);
            args.SetObserved();
        };
    }
}
