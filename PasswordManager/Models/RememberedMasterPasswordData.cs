namespace PasswordManager.Models;

public class RememberedMasterPasswordData
{
    public int Version { get; set; } = 1;

    public bool RememberEnabled { get; set; }

    public string ProtectedPassword { get; set; } = string.Empty;

    public string SavedAt { get; set; } = string.Empty;
}
