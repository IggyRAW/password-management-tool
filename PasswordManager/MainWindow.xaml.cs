using System.Windows;
using PasswordManager.Services;
using PasswordManager.ViewModels;
using PasswordManager.Views;

namespace PasswordManager;

public partial class MainWindow : Window
{
    private readonly ISessionService _sessionService;
    private readonly IMasterPasswordStorageService _masterPasswordStorage;
    private LoginViewModel? _loginViewModel;
    private MainViewModel? _mainViewModel;

    public MainWindow(ISessionService sessionService, IMasterPasswordStorageService masterPasswordStorage)
    {
        _sessionService = sessionService;
        _masterPasswordStorage = masterPasswordStorage;
        InitializeComponent();
        ShowLogin();
    }

    private async void ShowLogin()
    {
        if (_mainViewModel is not null)
        {
            _mainViewModel.LogoutRequested -= OnLogoutRequested;
            _mainViewModel = null;
        }

        _loginViewModel = new LoginViewModel(_sessionService, _masterPasswordStorage);
        _loginViewModel.LoginSucceeded += OnLoginSucceeded;

        var loginView = new LoginView { DataContext = _loginViewModel };
        ContentHost.Content = loginView;
        await _loginViewModel.InitializeAsync();
    }

    private void OnLoginSucceeded()
    {
        if (_loginViewModel is not null)
        {
            _loginViewModel.LoginSucceeded -= OnLoginSucceeded;
            _loginViewModel = null;
        }

        _mainViewModel = new MainViewModel(_sessionService);
        _mainViewModel.LogoutRequested += OnLogoutRequested;
        _mainViewModel.RefreshView();

        var mainView = new MainView { DataContext = _mainViewModel };
        ContentHost.Content = mainView;
    }

    private void OnLogoutRequested() => ShowLogin();
}
