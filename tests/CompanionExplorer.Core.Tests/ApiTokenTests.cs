using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CompanionExplorer.Api;
using CompanionExplorer.Core;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace CompanionExplorer.Core.Tests;

public class ApiTokenTests : IClassFixture<CompanionApiFactory>
{
    private readonly CompanionApiFactory _factory;

    public ApiTokenTests(CompanionApiFactory factory) => _factory = factory;

    [Theory]
    [InlineData("/health")]
    [InlineData("/file?path=C%3A%5Cno.jpg")]
    [InlineData("/folders?path=C%3A%5C")]
    [InlineData("/libraries")]
    [InlineData("/brain/settings")]
    public async Task Sin_token_responde_401(string path)
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task El_post_del_instalador_sin_encabezado_no_entra()
    {
        using var client = _factory.CreateClient();
        using var body = new FormUrlEncodedContent(new Dictionary<string, string>());
        var response = await client.PostAsync("/app/update/download", body);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task La_cookie_no_autoriza_un_post()
    {
        using var client = _factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Post, "/app/update/download");
        request.Headers.Add("Cookie", $"{ApiAccessToken.CookieName}={_factory.Token}");
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task La_cookie_si_autoriza_el_health()
    {
        using var client = _factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add("Cookie", $"{ApiAccessToken.CookieName}={_factory.Token}");
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task El_bearer_autoriza_y_la_marca_por_defecto_es_companion()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.Token);
        var health = await client.GetFromJsonAsync<HealthDto>("/health");
        var brand = await client.GetFromJsonAsync<BrandDto>("/brand");
        Assert.Equal("ok", health?.Status);
        Assert.Equal("companion", brand?.Id);
    }

    [Fact]
    public async Task Un_host_ajeno_es_400_y_no_se_abre_la_red_privada()
    {
        using var client = _factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _factory.Token);
        request.Headers.TryAddWithoutValidation("Host", "evil.example");
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var preflight = new HttpRequestMessage(HttpMethod.Options, "/health");
        preflight.Headers.TryAddWithoutValidation("Origin", "https://evil.example");
        preflight.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "GET");
        preflight.Headers.TryAddWithoutValidation("Access-Control-Request-Private-Network", "true");
        preflight.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _factory.Token);
        var cors = await client.SendAsync(preflight);
        Assert.False(cors.Headers.Contains("Access-Control-Allow-Private-Network"));
        Assert.False(cors.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task No_sirve_un_archivo_que_nadie_abrio_ni_habla_con_un_unc_nuevo()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.Token);

        var file = await client.GetAsync("/file?path=" + Uri.EscapeDataString("/tmp/companion-no-esta.jpg"));
        Assert.Equal(HttpStatusCode.Forbidden, file.StatusCode);

        var folder = await client.GetAsync("/folders?path=" + Uri.EscapeDataString(@"\\evil\share"));
        Assert.Equal(HttpStatusCode.Forbidden, folder.StatusCode);
        Assert.Contains("unc-approval-required", await folder.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Get_de_ajustes_no_devuelve_la_clave()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.Token);
        var json = await client.GetStringAsync("/brain/settings");
        Assert.DoesNotContain("providerApiKey", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("settingsPath", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("modelsDirectory", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Sin_token_en_produccion_no_arranca()
    {
        using var factory = new CompanionApiFactoryWithoutToken();
        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
        Assert.Contains("token", error.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    private sealed record HealthDto(string Status);
    private sealed record BrandDto(string Id);
}

public sealed class CompanionApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dataDir = Path.Combine(Path.GetTempPath(), "companion-api-" + Guid.NewGuid().ToString("N"));

    public CompanionApiFactory()
    {
        Token = ApiAccessToken.Generate();
        Directory.CreateDirectory(_dataDir);
    }

    public string Token { get; }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        ApplyEnvironment(Token, _dataDir);
        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        Configure(builder, _dataDir, Token);

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (Directory.Exists(_dataDir))
            Directory.Delete(_dataDir, recursive: true);
    }

    internal static void ApplyEnvironment(string? token, string dataDir)
    {
        Environment.SetEnvironmentVariable(ApiAccessToken.EnvironmentVariable, string.IsNullOrEmpty(token) ? null : token);
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Production");
        Environment.SetEnvironmentVariable("COMPANION_DATA_DIR", dataDir);
        Environment.SetEnvironmentVariable("COMPANION_SCAN_ON_START", "false");
        Environment.SetEnvironmentVariable("COMPANION_BRAND", "companion");
    }

    internal static void Configure(IWebHostBuilder builder, string dataDir, string token)
    {
        builder.UseSetting(HostDefaults.EnvironmentKey, "Production");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                [ApiAccessToken.EnvironmentVariable] = token,
                ["COMPANION_DATA_DIR"] = dataDir,
                ["COMPANION_SCAN_ON_START"] = "false",
                ["COMPANION_BRAND"] = "companion",
                ["AllowedHosts"] = "localhost;127.0.0.1"
            });
        });
    }
}

public sealed class CompanionApiFactoryWithoutToken : WebApplicationFactory<Program>
{
    private readonly string _dataDir = Path.Combine(Path.GetTempPath(), "companion-api-notoken-" + Guid.NewGuid().ToString("N"));

    public CompanionApiFactoryWithoutToken()
    {
        Directory.CreateDirectory(_dataDir);
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        CompanionApiFactory.ApplyEnvironment(null, _dataDir);
        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        CompanionApiFactory.Configure(builder, _dataDir, "");

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (Directory.Exists(_dataDir))
            Directory.Delete(_dataDir, recursive: true);
    }
}
