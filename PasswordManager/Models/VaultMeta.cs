namespace PasswordManager.Models;

public class VaultMeta
{
    public byte[] Salt { get; set; } = [];
    public int Iterations { get; set; }
    public string VerificationBlob { get; set; } = string.Empty;
}
