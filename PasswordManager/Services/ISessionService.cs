using PasswordManager.Models;

namespace PasswordManager.Services;

public interface ISessionService
{
    bool IsAuthenticated { get; }
    IReadOnlyList<PasswordEntry> Entries { get; }
    IReadOnlyList<Project> Projects { get; }
    IReadOnlyList<string> AllTags { get; }

    Task<bool> IsVaultInitializedAsync();
    Task<bool> SetupVaultAsync(string password);
    Task<bool> LoginAsync(string password);
    void Logout();
    Task RefreshEntriesAsync();
    Task RefreshProjectsAsync();
    Task<int> SaveEntryAsync(PasswordEntry entry);
    Task DeleteEntryAsync(int id);
    Task<int> SaveProjectAsync(Project project);
    Task DeleteProjectAsync(int id);
    PasswordEntry DecryptEntry(PasswordEntry encrypted);
    PasswordEntry EncryptEntry(PasswordEntry plain);
}
