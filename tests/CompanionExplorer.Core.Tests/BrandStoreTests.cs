using CompanionExplorer.Core;

namespace CompanionExplorer.Core.Tests;

public class BrandStoreTests
{
    [Fact]
    public void La_marca_por_defecto_es_companion()
    {
        using var root = new TempRepo();
        var store = BrandStore.Load(root.Path);

        Assert.Equal("companion", store.Current.Id);
        Assert.Equal("Companion Explorer", store.Current.ProductName);
        Assert.True(File.Exists(store.LogoPath));
    }

    [Fact]
    public void Companion_incluye_logos_manual_y_cerebro()
    {
        var repoRoot = RepoRoot.Find(typeof(BrandStoreTests).Assembly.Location);
        var store = BrandStore.Load(repoRoot, "companion");

        Assert.EndsWith("logo-manual.png", store.LogoManualPath);
        Assert.EndsWith("logo-brain.png", store.LogoBrainPath);
        Assert.EndsWith("app-icon-manual.ico", store.IconManualPath);
        Assert.EndsWith("app-icon-brain.ico", store.IconBrainPath);
        Assert.EndsWith("logo-manual-v2.gif", store.LogoManualAnimatedPath);
        Assert.EndsWith("logo-brain-animado-v2.gif", store.LogoBrainAnimatedPath);
        Assert.Equal(3600, store.LogoManualAnimatedMs);
        Assert.Equal(3400, store.LogoBrainAnimatedMs);
    }

    [Fact]
    public void Sin_gif_el_logo_queda_quieto()
    {
        using var root = new TempRepo();
        var store = BrandStore.Load(root.Path, "fanger");
        Assert.Null(store.LogoManualAnimatedPath);
        Assert.Null(store.LogoManualAnimatedMs);
        Assert.Null(store.LogoBrainAnimatedPath);
        Assert.Null(store.LogoBrainAnimatedMs);
    }

    [Fact]
    public void Fanger_solo_cambia_la_marca()
    {
        using var root = new TempRepo();
        var store = BrandStore.Load(root.Path, "fanger");

        Assert.Equal("fanger", store.Current.Id);
        Assert.Equal("Fanger", store.Current.PreloadTitle);
        Assert.NotEqual("Companion Explorer", store.Current.ProductName);
    }

    [Fact]
    public void Una_marca_desconocida_falla()
    {
        using var root = new TempRepo();
        var error = Assert.Throws<ArgumentException>(() => BrandStore.Load(root.Path, "otro"));
        Assert.Contains("otro", error.Message);
    }

    [Theory]
    [InlineData("fanger/..")]
    [InlineData("../companion")]
    [InlineData("..\\fanger")]
    [InlineData("otra")]
    public void Un_id_con_ruta_no_sale_de_brands(string brandId)
    {
        using var root = new TempRepo();
        Assert.Throws<ArgumentException>(() => BrandStore.Load(root.Path, brandId));
    }

    [Fact]
    public void Fanger_con_mayusculas_sigue_siendo_fanger()
    {
        using var root = new TempRepo();
        var store = BrandStore.Load(root.Path, "Fanger");
        Assert.Equal("fanger", store.Current.Id);
    }

    private sealed class TempRepo : IDisposable
    {
        public TempRepo()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "companion-" + Guid.NewGuid().ToString("N"));
            Write("companion", "Companion Explorer", "Companion");
            Write("fanger", "Fanger Scan", "Fanger");
        }

        public string Path { get; }

        public void Dispose() => Directory.Delete(Path, recursive: true);

        private void Write(string id, string productName, string preload)
        {
            var dir = System.IO.Path.Combine(Path, "brands", id);
            Directory.CreateDirectory(dir);
            var json = $$"""
                {
                  "id": "{{id}}",
                  "productName": "{{productName}}",
                  "windowTitle": "{{productName}}",
                  "preloadTitle": "{{preload}}"
                }
                """;
            File.WriteAllText(System.IO.Path.Combine(dir, "brand.json"), json);
            File.WriteAllText(System.IO.Path.Combine(dir, "logo.svg"), "<svg xmlns=\"http://www.w3.org/2000/svg\"/>");
        }
    }
}
