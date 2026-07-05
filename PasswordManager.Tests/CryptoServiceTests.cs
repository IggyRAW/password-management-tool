using System.Security.Cryptography;
using PasswordManager.Services;

namespace PasswordManager.Tests;

public class CryptoServiceTests
{
    private readonly CryptoService _cryptoService = new();

    [Fact]
    public void DeriveKey_WithSameInputs_ProducesSameKey()
    {
        var salt = _cryptoService.GenerateSalt();
        var key1 = _cryptoService.DeriveKey("test-password", salt, 10_000);
        var key2 = _cryptoService.DeriveKey("test-password", salt, 10_000);

        Assert.Equal(key1, key2);
    }

    [Fact]
    public void EncryptDecrypt_RoundTrip_ReturnsOriginalPlaintext()
    {
        var salt = _cryptoService.GenerateSalt();
        var key = _cryptoService.DeriveKey("test-password", salt, 10_000);
        const string plaintext = "super-secret-value";

        var encrypted = _cryptoService.Encrypt(plaintext, key);
        var decrypted = _cryptoService.Decrypt(encrypted, key);

        Assert.Equal(plaintext, decrypted);
    }

    [Fact]
    public void Encrypt_EmptyString_ReturnsEmpty()
    {
        var key = _cryptoService.DeriveKey("test-password", _cryptoService.GenerateSalt(), 10_000);
        Assert.Equal(string.Empty, _cryptoService.Encrypt(string.Empty, key));
        Assert.Equal(string.Empty, _cryptoService.Decrypt(string.Empty, key));
    }

    [Fact]
    public void VerifyPassword_WithCorrectPassword_ReturnsTrue()
    {
        const string password = "correct-password";
        var salt = _cryptoService.GenerateSalt();
        var iterations = 10_000;
        var key = _cryptoService.DeriveKey(password, salt, iterations);
        var verificationBlob = _cryptoService.CreateVerificationBlob(key);

        Assert.True(_cryptoService.VerifyPassword(password, salt, iterations, verificationBlob));
    }

    [Fact]
    public void VerifyPassword_WithWrongPassword_ReturnsFalse()
    {
        const string password = "correct-password";
        var salt = _cryptoService.GenerateSalt();
        var iterations = 10_000;
        var key = _cryptoService.DeriveKey(password, salt, iterations);
        var verificationBlob = _cryptoService.CreateVerificationBlob(key);

        Assert.False(_cryptoService.VerifyPassword("wrong-password", salt, iterations, verificationBlob));
    }

    [Fact]
    public void Decrypt_WithTamperedCiphertext_ThrowsCryptographicException()
    {
        var salt = _cryptoService.GenerateSalt();
        var key = _cryptoService.DeriveKey("test-password", salt, 10_000);
        var encrypted = _cryptoService.Encrypt("secret", key);
        var data = Convert.FromBase64String(encrypted);
        data[^1] ^= 0xFF;
        var tampered = Convert.ToBase64String(data);

        Assert.ThrowsAny<CryptographicException>(() => _cryptoService.Decrypt(tampered, key));
    }
}
