namespace PasswordManager.Helpers;

public static class TagParser
{
    public static List<string> Parse(string input) =>
        input.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Normalize)
            .Where(tag => !string.IsNullOrEmpty(tag))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    public static string Format(IEnumerable<string> tags) =>
        string.Join(", ", tags.OrderBy(tag => tag, StringComparer.OrdinalIgnoreCase));

    public static string Normalize(string tag) => tag.Trim().ToLowerInvariant();
}
