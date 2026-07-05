namespace PasswordManager.Services;

public interface IMasterPasswordStorageService
{
    string StoragePath { get; }

    Task<bool> HasRememberedPasswordAsync();

    Task SaveAsync(string masterPassword);

    Task<string?> LoadAsync();

    Task ClearAsync();
}
