using PasswordManager.Services;

namespace PasswordManager.Tests;

public class MasterPasswordStorageServiceTests : IDisposable
{
    private readonly string _tempFile;
    private readonly MasterPasswordStorageService _service;

    public MasterPasswordStorageServiceTests()
    {
        _tempFile = Path.Combine(Path.GetTempPath(), $"remembered-master-{Guid.NewGuid()}.json");
        _service = new MasterPasswordStorageService(_tempFile);
    }

    public void Dispose()
    {
        if (File.Exists(_tempFile))
        {
            File.Delete(_tempFile);
        }
    }

    [Fact]
    public async Task SaveAndLoad_RoundTrip_ReturnsOriginalPassword()
    {
        const string password = "my-secret-master-password";

        await _service.SaveAsync(password);

        Assert.True(await _service.HasRememberedPasswordAsync());
        Assert.Equal(password, await _service.LoadAsync());
    }

    [Fact]
    public async Task ClearAsync_RemovesStoredPassword()
    {
        await _service.SaveAsync("password-to-clear");
        await _service.ClearAsync();

        Assert.False(await _service.HasRememberedPasswordAsync());
        Assert.Null(await _service.LoadAsync());
    }
}
