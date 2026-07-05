using PasswordManager.Models;

namespace PasswordManager.Services;

public interface IDatabaseService
{
    string DatabasePath { get; }
    Task InitializeAsync();
    Task<bool> IsVaultInitializedAsync();
    Task CreateVaultAsync(byte[] salt, int iterations, string verificationBlob);
    Task<VaultMeta?> GetVaultMetaAsync();
    Task<List<Project>> GetAllProjectsAsync();
    Task<int> InsertProjectAsync(Project project);
    Task UpdateProjectAsync(Project project);
    Task DeleteProjectAsync(int id);
    Task<List<PasswordEntry>> GetAllEntriesAsync();
    Task<int> InsertEntryAsync(PasswordEntry entry);
    Task UpdateEntryAsync(PasswordEntry entry);
    Task DeleteEntryAsync(int id);
    Task SyncEntryTagsAsync(int entryId, IReadOnlyList<string> tags);
    Task<List<string>> GetAllTagNamesAsync();
}
