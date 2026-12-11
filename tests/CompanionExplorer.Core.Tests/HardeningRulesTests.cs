using CompanionExplorer.Api;
using CompanionExplorer.Core;
using CompanionExplorer.Core.Search;

namespace CompanionExplorer.Core.Tests;

public class HardeningRulesTests
{
    [Fact]
    public void El_token_solo_coincide_en_tiempo_constante_si_esta_bien_formado()
    {
        var token = ApiAccessToken.Generate();
        Assert.Equal(64, token.Length);
        Assert.True(ApiAccessToken.EqualsConstantTime(token, token));
        Assert.False(ApiAccessToken.EqualsConstantTime(token[..63], token));
        Assert.False(ApiAccessToken.EqualsConstantTime("no", token));
        Assert.Equal(token, ApiAccessToken.ReadBearer("Bearer " + token));
    }

    [Fact]
    public void El_directorio_de_datos_rechaza_unc_y_ajusta_permisos()
    {
        Assert.Throws<InvalidOperationException>(() => DataDirectoryGuard.EnsureLocal(@"\\servidor\datos"));

        var dir = Path.Combine(Path.GetTempPath(), "companion-acl-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        DataDirectoryGuard.Tighten(dir);
        if (!OperatingSystem.IsWindows())
        {
            var mode = File.GetUnixFileMode(dir);
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, mode);
        }
    }

    [Theory]
    [InlineData("CompanionExplorer-Setup.exe", true)]
    [InlineData("OtherSetup.exe", false)]
    [InlineData(@"..\CompanionExplorer-Setup.exe", false)]
    [InlineData("companionexplorer-setup.exe", false)]
    public void Solo_acepta_el_nombre_exacto_del_instalador(string name, bool allowed)
    {
        Assert.Equal(allowed, UpdateAssetRules.IsInstallerName(name));
    }

    [Theory]
    [InlineData("https://github.com/Ian9Franco/companion_explorer/releases/download/v1/CompanionExplorer-Setup.exe", true)]
    [InlineData("https://objects.githubusercontent.com/github-production-release-asset/x", true)]
    [InlineData("https://release-assets.githubusercontent.com/file", true)]
    [InlineData("http://github.com/file.exe", false)]
    [InlineData("https://evil.example/CompanionExplorer-Setup.exe", false)]
    [InlineData("https://user:pass@github.com/file.exe", false)]
    public void La_descarga_solo_sale_de_hosts_https_conocidos(string url, bool allowed)
    {
        Assert.Equal(allowed, UpdateAssetRules.IsAllowedHttpsUrl(url));
    }

    [Fact]
    public void El_instalador_no_hereda_secretos()
    {
        var previous = Environment.GetEnvironmentVariable(ApiAccessToken.EnvironmentVariable);
        Environment.SetEnvironmentVariable(ApiAccessToken.EnvironmentVariable, ApiAccessToken.Generate());
        Environment.SetEnvironmentVariable("COMPANION_BRAIN_PROVIDER_API_KEY", "sk-should-not-leak");
        try
        {
            var start = InstallerProcess.Create(Path.Combine(Path.GetTempPath(), UpdateAssetRules.InstallerName));
            Assert.False(start.UseShellExecute);
            Assert.Equal("cmd.exe", start.FileName);
            Assert.Contains("start \"\"", start.Arguments);
            Assert.Contains(".cmd", start.Arguments);
            var launcher = start.Arguments.Split('"').First(part => part.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase));
            var script = File.ReadAllText(launcher);
            Assert.Contains("/VERYSILENT", script);
            Assert.Contains("timeout /t 4", script);
            File.Delete(launcher);
            Assert.False(start.Environment.ContainsKey(ApiAccessToken.EnvironmentVariable));
            Assert.False(start.Environment.ContainsKey("COMPANION_BRAIN_PROVIDER_API_KEY"));
            Assert.False(start.Environment.ContainsKey("COMPANION_DATA_DIR"));
        }
        finally
        {
            Environment.SetEnvironmentVariable(ApiAccessToken.EnvironmentVariable, previous);
            Environment.SetEnvironmentVariable("COMPANION_BRAIN_PROVIDER_API_KEY", null);
        }
    }

    [Theory]
    [InlineData("image.onnx", true)]
    [InlineData(@"..\CompanionExplorer.Api.exe", false)]
    [InlineData("a/b.onnx", false)]
    [InlineData("..", false)]
    public void El_archivo_del_modelo_es_un_solo_segmento(string name, bool safe)
    {
        Assert.Equal(safe, ModelDownloadRules.IsSafeSegment(name));
    }

    [Fact]
    public void Un_modelo_sin_sha256_no_es_descargable()
    {
        Assert.False(ModelDownloadRules.IsSha256(""));
        Assert.False(ModelDownloadRules.IsSha256("abc"));
        Assert.True(ModelDownloadRules.IsSha256(new string('a', 64)));
        Assert.False(ModelDownloadRules.IsAllowedUrl("http://huggingface.co/model.onnx"));
        Assert.True(ModelDownloadRules.IsAllowedUrl("https://huggingface.co/model.onnx"));
    }

    [Theory]
    [InlineData("https://companion.local/index.html", false, true)]
    [InlineData("http://127.0.0.1:5080/file?path=a.svg", false, false)]
    [InlineData("https://evil.example/", false, false)]
    [InlineData("http://localhost:3000/", false, false)]
    [InlineData("http://localhost:3000/", true, true)]
    [InlineData("about:blank", false, true)]
    public void La_ventana_solo_navega_a_origenes_permitidos(string uri, bool dev, bool allowed)
    {
        Assert.Equal(allowed, WebViewNavigation.IsAllowed(uri, dev));
    }

    [Theory]
    [InlineData("https://github.com/Ian9Franco/companion_explorer", true)]
    [InlineData("https://github.com/Ian9Franco/companion_explorer/blob/main/LICENSE", true)]
    [InlineData("https://github.com/Ian9Franco", true)]
    [InlineData("https://ian-pontorno-portfolio.vercel.app/", true)]
    [InlineData("https://github.com/other/repo", false)]
    [InlineData("http://github.com/Ian9Franco/companion_explorer", false)]
    [InlineData("https://evil.example/", false)]
    public void El_pie_solo_abre_enlaces_https_conocidos(string uri, bool allowed)
    {
        Assert.Equal(allowed, WebViewNavigation.TryGetExternalBrowserUrl(uri, out var url));
        if (allowed)
            Assert.Equal(uri, url);
    }

    [Fact]
    public void Cerrar_para_actualizar_exige_el_origen_de_la_ventana()
    {
        Assert.True(WebViewNavigation.IsQuitOrigin("https://companion.local/index.html", false));
        Assert.False(WebViewNavigation.IsQuitOrigin("http://127.0.0.1:5080/file", false));
        Assert.False(WebViewNavigation.IsQuitOrigin("http://localhost:3000/", false));
        Assert.True(WebViewNavigation.IsQuitOrigin("http://localhost:3000/", true));
        Assert.True(WebViewNavigation.IsDevOverride("http://127.0.0.1:3001/"));
        Assert.False(WebViewNavigation.IsDevOverride("https://evil.example/"));
    }

    [Fact]
    public void El_instalador_se_lanza_si_el_sha256_publicado_coincide_sin_firma()
    {
        const string hash = "abcd1234abcd1234abcd1234abcd1234abcd1234abcd1234abcd1234abcd1234";
        Assert.True(
            InstallerLaunchPolicy.MayLaunch(hash, fileMatchesPublishedChecksum: true, authenticodeTrusted: false, out var ok),
            ok);
        Assert.False(
            InstallerLaunchPolicy.MayLaunch(hash, fileMatchesPublishedChecksum: false, authenticodeTrusted: false, out var bad),
            bad);
        Assert.Contains("SHA-256", bad, StringComparison.Ordinal);
    }

    [Fact]
    public void Sin_sha256_publicado_exige_firma_authenticode()
    {
        Assert.True(InstallerLaunchPolicy.MayLaunch(null, false, authenticodeTrusted: true, out var ok), ok);
        Assert.False(InstallerLaunchPolicy.MayLaunch(null, false, authenticodeTrusted: false, out var bad), bad);
        Assert.Contains(".sha256", bad, StringComparison.Ordinal);
        Assert.Contains("Authenticode", bad, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_exe_sin_firma_no_es_de_confianza()
    {
        var path = Path.Combine(Path.GetTempPath(), "ce-unsigned-" + Guid.NewGuid().ToString("N") + ".exe");
        File.WriteAllBytes(path, [0x4D, 0x5A, 0x00, 0x00]);
        try
        {
            var trust = new WindowsInstallerTrust();
            Assert.False(trust.TryVerify(path, out var error));
            Assert.False(string.IsNullOrWhiteSpace(error));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Un_unc_nuevo_queda_bloqueado_hasta_aprobarlo()
    {
        var gate = new MediaAccessGate();
        Assert.True(gate.TryGetBlockedUncHost(@"\\evil\share\foto.jpg", out var host));
        Assert.Equal("evil", host);
        Assert.False(gate.TryGetBlockedUncHost(@"\\", out _));
        Assert.True(MediaAccessGate.IsDevicePath(@"\\.\C:\foto.jpg"));
        Assert.True(MediaAccessGate.IsDevicePath(@"\\?\C:\foto.jpg"));

        gate.ApproveHost("evil");
        Assert.False(gate.TryGetBlockedUncHost(@"\\evil\share\foto.jpg", out _));
    }
}
