using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PasswordManager.Services;

namespace PasswordManager.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly ISessionService _sessionService;
    private readonly IMasterPasswordStorageService _masterPasswordStorage;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private string _confirmPassword = string.Empty;

    [ObservableProperty]
    private bool _isSetupMode;

    [ObservableProperty]
    private bool _isPasswordVisible;

    [ObservableProperty]
    private bool _rememberPassword;

    [ObservableProperty]
    private bool _hasStoredPassword;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    public LoginViewModel(ISessionService sessionService, IMasterPasswordStorageService masterPasswordStorage)
    {
        _sessionService = sessionService;
        _masterPasswordStorage = masterPasswordStorage;
    }

    public event Action? LoginSucceeded;

    public async Task InitializeAsync()
    {
        var isVaultInitialized = await _sessionService.IsVaultInitializedAsync();
        IsSetupMode = !isVaultInitialized;
        HasStoredPassword = await _masterPasswordStorage.HasRememberedPasswordAsync();
        RememberPassword = HasStoredPassword;
        ErrorMessage = string.Empty;

        AppLogger.Current.Information(
            IsSetupMode
                ? "Vault is not initialized. Setup mode enabled."
                : "Vault is initialized. Login mode enabled.");

        if (!IsSetupMode && HasStoredPassword)
        {
            AppLogger.Current.Debug("Attempting auto login with remembered master password.");
            await TryAutoLoginAsync();
        }
    }

    [RelayCommand]
    private async Task SubmitAsync()
    {
        if (IsBusy)
        {
            return;
        }

        ErrorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "マスターパスワードを入力してください。";
            return;
        }

        if (IsSetupMode)
        {
            if (Password != ConfirmPassword)
            {
                ErrorMessage = "確認用パスワードが一致しません。";
                return;
            }

            if (Password.Length < 8)
            {
                ErrorMessage = "マスターパスワードは8文字以上にしてください。";
                return;
            }
        }

        await AuthenticateAsync(Password, IsSetupMode);
    }

    [RelayCommand]
    private async Task ClearStoredPasswordAsync()
    {
        await _masterPasswordStorage.ClearAsync();
        HasStoredPassword = false;
        RememberPassword = false;
        ErrorMessage = string.Empty;
        StatusMessage = "保存したマスターパスワードを削除しました。";
    }

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    private async Task TryAutoLoginAsync()
    {
        var savedPassword = await _masterPasswordStorage.LoadAsync();
        if (string.IsNullOrEmpty(savedPassword))
        {
            HasStoredPassword = false;
            RememberPassword = false;
            return;
        }

        Password = savedPassword;
        await AuthenticateAsync(savedPassword, setup: false, fromAutoLogin: true);
    }

    private async Task AuthenticateAsync(string password, bool setup, bool fromAutoLogin = false)
    {
        IsBusy = true;
        try
        {
            var success = setup
                ? await _sessionService.SetupVaultAsync(password)
                : await _sessionService.LoginAsync(password);

            if (!success)
            {
                if (fromAutoLogin)
                {
                    AppLogger.Current.Warning("Auto login failed. Clearing remembered master password.");
                    await _masterPasswordStorage.ClearAsync();
                    HasStoredPassword = false;
                    RememberPassword = false;
                    Password = string.Empty;
                    ErrorMessage = "保存されたマスターパスワードが無効になったため削除しました。再度入力してください。";
                }
                else
                {
                    AppLogger.Current.Warning(setup ? "Vault setup failed." : "Login failed: invalid master password.");
                    ErrorMessage = setup
                        ? "Vault の初期化に失敗しました。"
                        : "マスターパスワードが正しくありません。";
                }

                return;
            }

            if (RememberPassword)
            {
                await _masterPasswordStorage.SaveAsync(password);
                HasStoredPassword = true;
            }
            else
            {
                await _masterPasswordStorage.ClearAsync();
                HasStoredPassword = false;
            }

            Password = string.Empty;
            ConfirmPassword = string.Empty;
            AppLogger.Current.Information(setup ? "Vault setup completed." : "Login succeeded.");
            LoginSucceeded?.Invoke();
        }
        catch (Exception ex)
        {
            AppLogger.Current.Error(setup ? "Vault setup failed with exception." : "Login failed with exception.", ex);
            ErrorMessage = setup
                ? "Vault の初期化中にエラーが発生しました。"
                : "ログイン中にエラーが発生しました。";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
