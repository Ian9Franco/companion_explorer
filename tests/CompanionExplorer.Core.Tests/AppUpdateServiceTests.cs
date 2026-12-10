using System.Text.Json;
using CompanionExplorer.Api;
using CompanionExplorer.Core;

namespace CompanionExplorer.Core.Tests;

public class AppUpdateServiceTests
{
    private static readonly JsonSerializerOptions GitHubJson = new()
    {
        PropertyNameCaseInsensitive = true
    };

    [Fact]
    public void GitHub_release_snake_case_expone_tag_e_instalador()
    {
        const string json = """
            {
              "tag_name": "v0.1.9",
              "html_url": "https://github.com/Ian9Franco/companion_explorer/releases/tag/v0.1.9",
              "assets": [
                {
                  "name": "CompanionExplorer-Setup.exe",
                  "browser_download_url": "https://github.com/Ian9Franco/companion_explorer/releases/download/v0.1.9/CompanionExplorer-Setup.exe"
                }
              ]
            }
            """;

        var release = JsonSerializer.Deserialize<AppUpdateService.GitHubRelease>(json, GitHubJson);
        Assert.NotNull(release);
        Assert.Equal("v0.1.9", release.TagName);

        var asset = AppUpdateService.SelectInstaller(release);
        Assert.NotNull(asset);
        Assert.Equal(UpdateAssetRules.InstallerName, asset.Name);
        Assert.True(UpdateAssetRules.IsAllowedHttpsUrl(asset.BrowserDownloadUrl));
    }

    [Fact]
    public void Detecta_parche_nuevo_frente_a_instalacion_vieja()
    {
        Assert.True(AppVersion.IsNewer("0.1.9", "0.1.7"));
        Assert.False(AppVersion.IsNewer("0.1.7", "0.1.7"));
    }
}