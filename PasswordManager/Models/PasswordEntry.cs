namespace PasswordManager.Models;

public class PasswordEntry
{
    public int Id { get; set; }
    public int? ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public EntryCategory Category { get; set; }
    public string Title { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = [];
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public string UsernameEnc { get; set; } = string.Empty;
    public string PasswordEnc { get; set; } = string.Empty;
    public string UrlEnc { get; set; } = string.Empty;
    public string NotesEnc { get; set; } = string.Empty;
}
