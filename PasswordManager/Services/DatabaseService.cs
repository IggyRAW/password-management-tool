using System.IO;
using Microsoft.Data.Sqlite;
using PasswordManager.Helpers;
using PasswordManager.Models;

namespace PasswordManager.Services;

public class DatabaseService : IDatabaseService
{
    private readonly string _connectionString;

    public DatabaseService(string? databasePath = null)
    {
        DatabasePath = databasePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PasswordManager",
            "vault.db");

        var directory = Path.GetDirectoryName(DatabasePath)!;
        Directory.CreateDirectory(directory);
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath
        }.ToString();
    }

    public string DatabasePath { get; }

    public async Task InitializeAsync()
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS VaultMeta (
                Id INTEGER PRIMARY KEY CHECK (Id = 1),
                Salt BLOB NOT NULL,
                Iterations INTEGER NOT NULL,
                VerificationBlob TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Projects (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL UNIQUE COLLATE NOCASE,
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Entries (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ProjectId INTEGER NULL,
                Category INTEGER NOT NULL,
                Title TEXT NOT NULL,
                UsernameEnc TEXT,
                PasswordEnc TEXT NOT NULL,
                UrlEnc TEXT,
                NotesEnc TEXT,
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NOT NULL,
                FOREIGN KEY (ProjectId) REFERENCES Projects(Id) ON DELETE SET NULL
            );

            CREATE TABLE IF NOT EXISTS Tags (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL UNIQUE COLLATE NOCASE
            );

            CREATE TABLE IF NOT EXISTS EntryTags (
                EntryId INTEGER NOT NULL,
                TagId INTEGER NOT NULL,
                PRIMARY KEY (EntryId, TagId),
                FOREIGN KEY (EntryId) REFERENCES Entries(Id) ON DELETE CASCADE,
                FOREIGN KEY (TagId) REFERENCES Tags(Id) ON DELETE CASCADE
            );
            """;
        await command.ExecuteNonQueryAsync();

        await MigrateSchemaAsync(connection);
        AppLogger.Current.Information($"Database initialized. Path={DatabasePath}");
    }

    public async Task<bool> IsVaultInitializedAsync()
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(1) FROM VaultMeta WHERE Id = 1;";
        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result) > 0;
    }

    public async Task CreateVaultAsync(byte[] salt, int iterations, string verificationBlob)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO VaultMeta (Id, Salt, Iterations, VerificationBlob)
            VALUES (1, $salt, $iterations, $verificationBlob);
            """;
        command.Parameters.AddWithValue("$salt", salt);
        command.Parameters.AddWithValue("$iterations", iterations);
        command.Parameters.AddWithValue("$verificationBlob", verificationBlob);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<VaultMeta?> GetVaultMetaAsync()
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Salt, Iterations, VerificationBlob
            FROM VaultMeta
            WHERE Id = 1;
            """;

        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        var salt = (byte[])reader.GetValue(0);

        return new VaultMeta
        {
            Salt = salt,
            Iterations = reader.GetInt32(1),
            VerificationBlob = reader.GetString(2)
        };
    }

    public async Task<List<Project>> GetAllProjectsAsync()
    {
        var projects = new List<Project>();

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, Name, CreatedAt, UpdatedAt
            FROM Projects
            ORDER BY Name COLLATE NOCASE;
            """;

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            projects.Add(new Project
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1),
                CreatedAt = DateTime.Parse(reader.GetString(2)),
                UpdatedAt = DateTime.Parse(reader.GetString(3))
            });
        }

        return projects;
    }

    public async Task<int> InsertProjectAsync(Project project)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Projects (Name, CreatedAt, UpdatedAt)
            VALUES ($name, $createdAt, $updatedAt);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$name", project.Name.Trim());
        command.Parameters.AddWithValue("$createdAt", project.CreatedAt.ToString("O"));
        command.Parameters.AddWithValue("$updatedAt", project.UpdatedAt.ToString("O"));
        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    public async Task UpdateProjectAsync(Project project)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Projects
            SET Name = $name,
                UpdatedAt = $updatedAt
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$id", project.Id);
        command.Parameters.AddWithValue("$name", project.Name.Trim());
        command.Parameters.AddWithValue("$updatedAt", project.UpdatedAt.ToString("O"));
        await command.ExecuteNonQueryAsync();
    }

    public async Task DeleteProjectAsync(int id)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Projects WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<List<PasswordEntry>> GetAllEntriesAsync()
    {
        var entries = new List<PasswordEntry>();
        var entryTags = await LoadEntryTagsMapAsync();

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT e.Id, e.ProjectId, p.Name, e.Category, e.Title,
                   e.UsernameEnc, e.PasswordEnc, e.UrlEnc, e.NotesEnc,
                   e.CreatedAt, e.UpdatedAt
            FROM Entries e
            LEFT JOIN Projects p ON e.ProjectId = p.Id
            ORDER BY p.Name COLLATE NOCASE, e.Title COLLATE NOCASE;
            """;

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var entryId = reader.GetInt32(0);
            entries.Add(new PasswordEntry
            {
                Id = entryId,
                ProjectId = reader.IsDBNull(1) ? null : reader.GetInt32(1),
                ProjectName = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                Category = (EntryCategory)reader.GetInt32(3),
                Title = reader.GetString(4),
                UsernameEnc = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                PasswordEnc = reader.GetString(6),
                UrlEnc = reader.IsDBNull(7) ? string.Empty : reader.GetString(7),
                NotesEnc = reader.IsDBNull(8) ? string.Empty : reader.GetString(8),
                CreatedAt = DateTime.Parse(reader.GetString(9)),
                UpdatedAt = DateTime.Parse(reader.GetString(10)),
                Tags = entryTags.TryGetValue(entryId, out var tags) ? tags : []
            });
        }

        return entries;
    }

    public async Task<int> InsertEntryAsync(PasswordEntry entry)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Entries (ProjectId, Category, Title, UsernameEnc, PasswordEnc, UrlEnc, NotesEnc, CreatedAt, UpdatedAt)
            VALUES ($projectId, $category, $title, $usernameEnc, $passwordEnc, $urlEnc, $notesEnc, $createdAt, $updatedAt);
            SELECT last_insert_rowid();
            """;
        AddEntryParameters(command, entry);
        var result = await command.ExecuteScalarAsync();
        var entryId = Convert.ToInt32(result);
        await SyncEntryTagsAsync(entryId, entry.Tags);
        return entryId;
    }

    public async Task UpdateEntryAsync(PasswordEntry entry)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Entries
            SET ProjectId = $projectId,
                Category = $category,
                Title = $title,
                UsernameEnc = $usernameEnc,
                PasswordEnc = $passwordEnc,
                UrlEnc = $urlEnc,
                NotesEnc = $notesEnc,
                UpdatedAt = $updatedAt
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$id", entry.Id);
        AddEntryParameters(command, entry);
        await command.ExecuteNonQueryAsync();
        await SyncEntryTagsAsync(entry.Id, entry.Tags);
    }

    public async Task DeleteEntryAsync(int id)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Entries WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);
        await command.ExecuteNonQueryAsync();
    }

    public async Task SyncEntryTagsAsync(int entryId, IReadOnlyList<string> tags)
    {
        var normalizedTags = tags
            .Select(TagParser.Normalize)
            .Where(tag => !string.IsNullOrEmpty(tag))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync();

        try
        {
            await using (var deleteCommand = connection.CreateCommand())
            {
                deleteCommand.Transaction = transaction;
                deleteCommand.CommandText = "DELETE FROM EntryTags WHERE EntryId = $entryId;";
                deleteCommand.Parameters.AddWithValue("$entryId", entryId);
                await deleteCommand.ExecuteNonQueryAsync();
            }

            foreach (var tagName in normalizedTags)
            {
                var tagId = await EnsureTagAsync(connection, transaction, tagName);
                await using var insertCommand = connection.CreateCommand();
                insertCommand.Transaction = transaction;
                insertCommand.CommandText = """
                    INSERT OR IGNORE INTO EntryTags (EntryId, TagId)
                    VALUES ($entryId, $tagId);
                    """;
                insertCommand.Parameters.AddWithValue("$entryId", entryId);
                insertCommand.Parameters.AddWithValue("$tagId", tagId);
                await insertCommand.ExecuteNonQueryAsync();
            }

            await CleanupUnusedTagsAsync(connection, transaction);
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<List<string>> GetAllTagNamesAsync()
    {
        var tags = new List<string>();

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Name
            FROM Tags
            ORDER BY Name COLLATE NOCASE;
            """;

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            tags.Add(reader.GetString(0));
        }

        return tags;
    }

    private static async Task MigrateSchemaAsync(SqliteConnection connection)
    {
        if (!await ColumnExistsAsync(connection, "Entries", "ProjectId"))
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "ALTER TABLE Entries ADD COLUMN ProjectId INTEGER NULL;";
            await command.ExecuteNonQueryAsync();
        }
    }

    private static async Task<bool> ColumnExistsAsync(SqliteConnection connection, string tableName, string columnName)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA table_info({tableName});";

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            if (string.Equals(reader.GetString(1), columnName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private async Task<Dictionary<int, List<string>>> LoadEntryTagsMapAsync()
    {
        var entryTags = new Dictionary<int, List<string>>();

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT et.EntryId, t.Name
            FROM EntryTags et
            INNER JOIN Tags t ON et.TagId = t.Id
            ORDER BY t.Name COLLATE NOCASE;
            """;

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var entryId = reader.GetInt32(0);
            var tagName = reader.GetString(1);
            if (!entryTags.TryGetValue(entryId, out var tags))
            {
                tags = [];
                entryTags[entryId] = tags;
            }

            tags.Add(tagName);
        }

        return entryTags;
    }

    private static async Task<int> EnsureTagAsync(SqliteConnection connection, SqliteTransaction transaction, string tagName)
    {
        await using var selectCommand = connection.CreateCommand();
        selectCommand.Transaction = transaction;
        selectCommand.CommandText = "SELECT Id FROM Tags WHERE Name = $name COLLATE NOCASE;";
        selectCommand.Parameters.AddWithValue("$name", tagName);
        var existing = await selectCommand.ExecuteScalarAsync();
        if (existing is not null)
        {
            return Convert.ToInt32(existing);
        }

        await using var insertCommand = connection.CreateCommand();
        insertCommand.Transaction = transaction;
        insertCommand.CommandText = """
            INSERT INTO Tags (Name) VALUES ($name);
            SELECT last_insert_rowid();
            """;
        insertCommand.Parameters.AddWithValue("$name", tagName);
        var result = await insertCommand.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    private static async Task CleanupUnusedTagsAsync(SqliteConnection connection, SqliteTransaction transaction)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            DELETE FROM Tags
            WHERE Id NOT IN (SELECT DISTINCT TagId FROM EntryTags);
            """;
        await command.ExecuteNonQueryAsync();
    }

    private static void AddEntryParameters(SqliteCommand command, PasswordEntry entry)
    {
        command.Parameters.AddWithValue("$projectId", entry.ProjectId.HasValue ? entry.ProjectId.Value : DBNull.Value);
        command.Parameters.AddWithValue("$category", (int)entry.Category);
        command.Parameters.AddWithValue("$title", entry.Title);
        command.Parameters.AddWithValue("$usernameEnc", string.IsNullOrEmpty(entry.UsernameEnc) ? DBNull.Value : entry.UsernameEnc);
        command.Parameters.AddWithValue("$passwordEnc", entry.PasswordEnc);
        command.Parameters.AddWithValue("$urlEnc", string.IsNullOrEmpty(entry.UrlEnc) ? DBNull.Value : entry.UrlEnc);
        command.Parameters.AddWithValue("$notesEnc", string.IsNullOrEmpty(entry.NotesEnc) ? DBNull.Value : entry.NotesEnc);
        command.Parameters.AddWithValue("$createdAt", entry.CreatedAt.ToString("O"));
        command.Parameters.AddWithValue("$updatedAt", entry.UpdatedAt.ToString("O"));
    }
}
