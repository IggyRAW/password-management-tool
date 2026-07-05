namespace PasswordManager.Services;

public interface ICryptoService
{
    int DefaultIterations { get; }
    int SaltSize { get; }
    int KeySize { get; }

    byte[] GenerateSalt();
    byte[] DeriveKey(string password, byte[] salt, int iterations);
    string Encrypt(string plaintext, byte[] key);
    string Decrypt(string ciphertext, byte[] key);
    string CreateVerificationBlob(byte[] key);
    bool VerifyPassword(string password, byte[] salt, int iterations, string verificationBlob);
}
