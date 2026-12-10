using CompanionExplorer.Core.Search;

namespace CompanionExplorer.Core.Tests;

public class BrainSecretStoreTests
{
    [Fact]
    public void Guarda_y_lee_api_key_cifrada()
    {
        var dir = Path.Combine(Path.GetTempPath(), "companion-secret-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var store = new BrainSecretStore(dir);
        var keyPath = Path.Combine(dir, "brain.provider.key");

        if (!OperatingSystem.IsWindows())
        {
            Assert.Throws<PlatformNotSupportedException>(() => store.SaveApiKey("sk-test-123"));
            Assert.False(File.Exists(keyPath));
            Assert.False(File.Exists(keyPath + ".aes"));
            return;
        }

        store.SaveApiKey("sk-test-123");
        Assert.True(store.HasApiKey());
        Assert.True(store.TryReadApiKey(out var key));
        Assert.Equal("sk-test-123", key);
        Assert.DoesNotContain("sk-test-123", File.ReadAllText(keyPath));

        store.ClearApiKey();
        Assert.False(store.HasApiKey());
        Assert.False(File.Exists(keyPath));
    }

    [Fact]
    public void Clear_borra_el_resto_aes()
    {
        var dir = Path.Combine(Path.GetTempPath(), "companion-secret-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var leftover = Path.Combine(dir, "brain.provider.key.aes");
        File.WriteAllBytes(leftover, [1, 2, 3]);

        new BrainSecretStore(dir).ClearApiKey();

        Assert.False(File.Exists(leftover));
    }
}
