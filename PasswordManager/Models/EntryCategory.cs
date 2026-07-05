namespace PasswordManager.Models;

public enum EntryCategory
{
    Aws = 0,
    Database = 1,
    Server = 2,
    Api = 3,
    WebAccount = 4
}

public static class EntryCategoryExtensions
{
    public static string ToDisplayName(this EntryCategory category) => category switch
    {
        EntryCategory.Aws => "AWS",
        EntryCategory.Database => "Database",
        EntryCategory.Server => "Server",
        EntryCategory.Api => "API",
        EntryCategory.WebAccount => "Web Account",
        _ => category.ToString()
    };
}
