using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PasswordManager.Models;

namespace PasswordManager.Services;

public class MasterPasswordStorageService : IMasterPasswordStorageService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public MasterPasswordStorageService(string? storagePath = null)
    {
        StoragePath = storagePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PasswordManager",
            "remembered-master.json");

        var directory = Path.GetDirectoryName(StoragePath)!;
        Directory.CreateDirectory(directory);
    }

    public string StoragePath { get; }

    public Task<bool> HasRememberedPasswordAsync()
    {
        if (!File.Exists(StoragePath))
        {
            return Task.FromResult(false);
        }

        try
        {
            var json = File.ReadAllText(StoragePath);
            var data = JsonSerializer.Deserialize<RememberedMasterPasswordData>(json);
            return Task.FromResult(data is { RememberEnabled: true } && !string.IsNullOrEmpty(data.ProtectedPassword));
        }
        catch
        {
            return Task.FromResult(false);
        }
    }

    public async Task SaveAsync(string masterPassword)
    {
        var protectedBytes = ProtectedData.Protect(
            Encoding.UTF8.GetBytes(masterPassword),
            optionalEntropy: null,
            DataProtectionScope.CurrentUser);

        var data = new RememberedMasterPasswordData
        {
            RememberEnabled = true,
            ProtectedPassword = Convert.ToBase64String(protectedBytes),
            SavedAt = DateTime.UtcNow.ToString("O")
        };

        var json = JsonSerializer.Serialize(data, JsonOptions);
        await File.WriteAllTextAsync(StoragePath, json);
    }

    public async Task<string?> LoadAsync()
    {
        if (!File.Exists(StoragePath))
        {
            return null;
        }

        try
        {
            var json = await File.ReadAllTextAsync(StoragePath);
            var data = JsonSerializer.Deserialize<RememberedMasterPasswordData>(json);
            if (data is not { RememberEnabled: true } || string.IsNullOrEmpty(data.ProtectedPassword))
            {
                return null;
            }

            var protectedBytes = Convert.FromBase64String(data.ProtectedPassword);
            var plainBytes = ProtectedData.Unprotect(protectedBytes, optionalEntropy: null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(plainBytes);
        }
        catch
        {
            await ClearAsync();
            return null;
        }
    }

    public Task ClearAsync()
    {
        if (File.Exists(StoragePath))
        {
            File.Delete(StoragePath);
        }

        return Task.CompletedTask;
    }
}
