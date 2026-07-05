using System.Security.Cryptography;
using System.Text;

namespace PasswordManager.Services;

public class CryptoService : ICryptoService
{
    public const string VerificationPlaintext = "VAULT_OK";

    public int DefaultIterations => 600_000;
    public int SaltSize => 32;
    public int KeySize => 32;

    private const int NonceSize = 12;
    private const int TagSize = 16;

    public byte[] GenerateSalt()
    {
        var salt = new byte[SaltSize];
        RandomNumberGenerator.Fill(salt);
        return salt;
    }

    public byte[] DeriveKey(string password, byte[] salt, int iterations)
    {
        return Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            KeySize);
    }

    public string Encrypt(string plaintext, byte[] key)
    {
        if (string.IsNullOrEmpty(plaintext))
        {
            return string.Empty;
        }

        var nonce = new byte[NonceSize];
        RandomNumberGenerator.Fill(nonce);

        var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
        var ciphertext = new byte[plaintextBytes.Length];
        var tag = new byte[TagSize];

        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(nonce, plaintextBytes, ciphertext, tag);

        var result = new byte[NonceSize + TagSize + ciphertext.Length];
        Buffer.BlockCopy(nonce, 0, result, 0, NonceSize);
        Buffer.BlockCopy(tag, 0, result, NonceSize, TagSize);
        Buffer.BlockCopy(ciphertext, 0, result, NonceSize + TagSize, ciphertext.Length);

        return Convert.ToBase64String(result);
    }

    public string Decrypt(string ciphertext, byte[] key)
    {
        if (string.IsNullOrEmpty(ciphertext))
        {
            return string.Empty;
        }

        var data = Convert.FromBase64String(ciphertext);
        if (data.Length < NonceSize + TagSize)
        {
            throw new CryptographicException("Invalid ciphertext format.");
        }

        var nonce = new byte[NonceSize];
        var tag = new byte[TagSize];
        var encrypted = new byte[data.Length - NonceSize - TagSize];

        Buffer.BlockCopy(data, 0, nonce, 0, NonceSize);
        Buffer.BlockCopy(data, NonceSize, tag, 0, TagSize);
        Buffer.BlockCopy(data, NonceSize + TagSize, encrypted, 0, encrypted.Length);

        var plaintext = new byte[encrypted.Length];
        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(nonce, encrypted, tag, plaintext);

        return Encoding.UTF8.GetString(plaintext);
    }

    public string CreateVerificationBlob(byte[] key) => Encrypt(VerificationPlaintext, key);

    public bool VerifyPassword(string password, byte[] salt, int iterations, string verificationBlob)
    {
        var key = DeriveKey(password, salt, iterations);
        try
        {
            var decrypted = Decrypt(verificationBlob, key);
            return decrypted == VerificationPlaintext;
        }
        catch (CryptographicException)
        {
            return false;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }
}
