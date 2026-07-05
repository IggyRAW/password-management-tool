using System.Collections.ObjectModel;
using System.Security.Cryptography;
using PasswordManager.Models;

namespace PasswordManager.Services;

public class SessionService : ISessionService
{
    private readonly ICryptoService _cryptoService;
    private readonly IDatabaseService _databaseService;
    private byte[]? _key;
    private readonly ObservableCollection<PasswordEntry> _entries = [];
    private readonly ObservableCollection<Project> _projects = [];
    private readonly ObservableCollection<string> _allTags = [];

    public SessionService(ICryptoService cryptoService, IDatabaseService databaseService)
    {
        _cryptoService = cryptoService;
        _databaseService = databaseService;
    }

    public bool IsAuthenticated => _key is not null;
    public IReadOnlyList<PasswordEntry> Entries => _entries;
    public IReadOnlyList<Project> Projects => _projects;
    public IReadOnlyList<string> AllTags => _allTags;

    public Task<bool> IsVaultInitializedAsync() => _databaseService.IsVaultInitializedAsync();

    public async Task<bool> SetupVaultAsync(string password)
    {
        if (await _databaseService.IsVaultInitializedAsync())
        {
            return false;
        }

        var salt = _cryptoService.GenerateSalt();
        var iterations = _cryptoService.DefaultIterations;
        var key = _cryptoService.DeriveKey(password, salt, iterations);
        var verificationBlob = _cryptoService.CreateVerificationBlob(key);

        await _databaseService.CreateVaultAsync(salt, iterations, verificationBlob);
        SetSessionKey(key);
        _entries.Clear();
        _projects.Clear();
        _allTags.Clear();
        AppLogger.Current.Information("Vault created.");
        return true;
    }

    public async Task<bool> LoginAsync(string password)
    {
        var meta = await _databaseService.GetVaultMetaAsync();
        if (meta is null)
        {
            AppLogger.Current.Warning("Login failed: vault metadata not found.");
            return false;
        }

        if (!_cryptoService.VerifyPassword(password, meta.Salt, meta.Iterations, meta.VerificationBlob))
        {
            AppLogger.Current.Warning("Login failed: master password verification failed.");
            return false;
        }

        var key = _cryptoService.DeriveKey(password, meta.Salt, meta.Iterations);
        SetSessionKey(key);
        await RefreshProjectsAsync();
        await RefreshEntriesAsync();
        AppLogger.Current.Information($"Login succeeded. Loaded {_entries.Count} entries and {_projects.Count} projects.");
        return true;
    }

    public void Logout()
    {
        if (_key is not null)
        {
            CryptographicOperations.ZeroMemory(_key);
            _key = null;
        }

        _entries.Clear();
        _projects.Clear();
        _allTags.Clear();
        AppLogger.Current.Information("Session logged out.");
    }

    public async Task RefreshProjectsAsync()
    {
        EnsureAuthenticated();
        var projects = await _databaseService.GetAllProjectsAsync();
        ReplaceProjects(projects);
    }

    public async Task RefreshEntriesAsync()
    {
        EnsureAuthenticated();
        var encryptedEntries = await _databaseService.GetAllEntriesAsync();
        ReplaceEntries(encryptedEntries.Select(DecryptEntry));
        await RefreshTagsAsync();
    }

    public async Task<int> SaveEntryAsync(PasswordEntry entry)
    {
        EnsureAuthenticated();
        var encrypted = EncryptEntry(entry);
        var now = DateTime.UtcNow;

        if (entry.Id == 0)
        {
            encrypted.CreatedAt = now;
            encrypted.UpdatedAt = now;
            var id = await _databaseService.InsertEntryAsync(encrypted);
            encrypted.Id = id;
            var decrypted = DecryptEntry(encrypted);
            _entries.Add(decrypted);
            SortEntries();
            await RefreshTagsAsync();
            AppLogger.Current.Information($"Entry created. Id={id}, Title='{entry.Title}'");
            return id;
        }

        encrypted.UpdatedAt = now;
        await _databaseService.UpdateEntryAsync(encrypted);
        var updated = DecryptEntry(encrypted);
        var index = FindEntryIndex(updated.Id);
        if (index >= 0)
        {
            _entries[index] = updated;
        }

        SortEntries();
        await RefreshTagsAsync();
        AppLogger.Current.Information($"Entry updated. Id={updated.Id}, Title='{updated.Title}'");
        return updated.Id;
    }

    public async Task DeleteEntryAsync(int id)
    {
        EnsureAuthenticated();
        await _databaseService.DeleteEntryAsync(id);
        var index = FindEntryIndex(id);
        if (index >= 0)
        {
            _entries.RemoveAt(index);
        }

        await RefreshTagsAsync();
        AppLogger.Current.Information($"Entry deleted. Id={id}");
    }

    public async Task<int> SaveProjectAsync(Project project)
    {
        EnsureAuthenticated();
        var now = DateTime.UtcNow;

        if (project.Id == 0)
        {
            project.CreatedAt = now;
            project.UpdatedAt = now;
            var id = await _databaseService.InsertProjectAsync(project);
            project.Id = id;
            _projects.Add(project);
            SortProjects();
            return id;
        }

        project.UpdatedAt = now;
        await _databaseService.UpdateProjectAsync(project);
        var index = FindProjectIndex(project.Id);
        if (index >= 0)
        {
            _projects[index] = project;
        }

        await RefreshEntriesAsync();
        SortProjects();
        return project.Id;
    }

    public async Task DeleteProjectAsync(int id)
    {
        EnsureAuthenticated();
        await _databaseService.DeleteProjectAsync(id);
        var index = FindProjectIndex(id);
        if (index >= 0)
        {
            _projects.RemoveAt(index);
        }

        await RefreshEntriesAsync();
    }

    public PasswordEntry DecryptEntry(PasswordEntry encrypted)
    {
        EnsureAuthenticated();
        return new PasswordEntry
        {
            Id = encrypted.Id,
            ProjectId = encrypted.ProjectId,
            ProjectName = encrypted.ProjectName,
            Category = encrypted.Category,
            Title = encrypted.Title,
            Tags = encrypted.Tags.ToList(),
            Username = _cryptoService.Decrypt(encrypted.UsernameEnc, _key!),
            Password = _cryptoService.Decrypt(encrypted.PasswordEnc, _key!),
            Url = _cryptoService.Decrypt(encrypted.UrlEnc, _key!),
            Notes = _cryptoService.Decrypt(encrypted.NotesEnc, _key!),
            CreatedAt = encrypted.CreatedAt,
            UpdatedAt = encrypted.UpdatedAt
        };
    }

    public PasswordEntry EncryptEntry(PasswordEntry plain)
    {
        EnsureAuthenticated();
        return new PasswordEntry
        {
            Id = plain.Id,
            ProjectId = plain.ProjectId,
            ProjectName = plain.ProjectName,
            Category = plain.Category,
            Title = plain.Title,
            Tags = plain.Tags.ToList(),
            UsernameEnc = _cryptoService.Encrypt(plain.Username, _key!),
            PasswordEnc = _cryptoService.Encrypt(plain.Password, _key!),
            UrlEnc = _cryptoService.Encrypt(plain.Url, _key!),
            NotesEnc = _cryptoService.Encrypt(plain.Notes, _key!),
            CreatedAt = plain.CreatedAt,
            UpdatedAt = plain.UpdatedAt
        };
    }

    private async Task RefreshTagsAsync()
    {
        var tags = await _databaseService.GetAllTagNamesAsync();
        _allTags.Clear();
        foreach (var tag in tags)
        {
            _allTags.Add(tag);
        }
    }

    private void ReplaceProjects(IEnumerable<Project> projects)
    {
        _projects.Clear();
        foreach (var project in projects.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase))
        {
            _projects.Add(project);
        }
    }

    private void ReplaceEntries(IEnumerable<PasswordEntry> entries)
    {
        _entries.Clear();
        foreach (var entry in entries.OrderBy(e => e.ProjectName, StringComparer.OrdinalIgnoreCase)
                                      .ThenBy(e => e.Title, StringComparer.OrdinalIgnoreCase))
        {
            _entries.Add(entry);
        }
    }

    private void SortEntries()
    {
        var sorted = _entries
            .OrderBy(e => e.ProjectName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(e => e.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();
        _entries.Clear();
        foreach (var entry in sorted)
        {
            _entries.Add(entry);
        }
    }

    private void SortProjects()
    {
        var sorted = _projects.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
        _projects.Clear();
        foreach (var project in sorted)
        {
            _projects.Add(project);
        }
    }

    private int FindEntryIndex(int id)
    {
        for (var i = 0; i < _entries.Count; i++)
        {
            if (_entries[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }

    private int FindProjectIndex(int id)
    {
        for (var i = 0; i < _projects.Count; i++)
        {
            if (_projects[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }

    private void SetSessionKey(byte[] key)
    {
        if (_key is not null)
        {
            CryptographicOperations.ZeroMemory(_key);
        }

        _key = key;
    }

    private void EnsureAuthenticated()
    {
        if (_key is null)
        {
            throw new InvalidOperationException("Session is not authenticated.");
        }
    }
}
