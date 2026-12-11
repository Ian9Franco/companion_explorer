using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using CompanionExplorer.Core;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;

namespace CompanionExplorer.Host;

public partial class MainWindow : Window
{
    private BrandStore? _brandStore;
    private bool _allowDevLocal;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        var brandId = Environment.GetEnvironmentVariable("COMPANION_BRAND");
        try
        {
            _brandStore = BrandStore.Load(AppContext.BaseDirectory, brandId);
            Title = _brandStore.Current.WindowTitle;
            BrandIcons.Apply(this, _brandStore, brainMode: false);
        }
        catch
        {
            Title = "Companion Explorer";
        }

        var userData = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CompanionExplorer",
            "webview");
        Directory.CreateDirectory(userData);
        var environment = await CoreWebView2Environment.CreateAsync(null, userData);
        await Vista.EnsureCoreWebView2Async(environment);

        var core = Vista.CoreWebView2;
        var devSwitch = string.Equals(Environment.GetEnvironmentVariable("COMPANION_DEV_WEB"), "1", StringComparison.Ordinal);
        core.Settings.AreDevToolsEnabled = devSwitch;
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.AreDefaultScriptDialogsEnabled = false;

        var configuredUrl = Environment.GetEnvironmentVariable("COMPANION_WEB_URL");
        var staticDir = FindStaticExportDirectory();
        string? startUrl = null;

        if (devSwitch && WebViewNavigation.IsDevOverride(configuredUrl))
        {
            _allowDevLocal = true;
            startUrl = configuredUrl;
        }
        else if (staticDir is not null)
        {
            core.SetVirtualHostNameToFolderMapping(
                "companion.local",
                staticDir,
                CoreWebView2HostResourceAccessKind.DenyCors);
            startUrl = "https://companion.local/index.html";
        }
        else
        {
            _allowDevLocal = true;
            startUrl = "http://localhost:3000";
        }

        var token = ApiLifetime.Token ?? ApiTokenFile.LoadOrCreate();
        await core.AddScriptToExecuteOnDocumentCreatedAsync(TokenScript(token));
        IssueLoopbackCookie(core, token);
        core.AddWebResourceRequestedFilter("http://127.0.0.1:5080/*", CoreWebView2WebResourceContext.All);
        core.WebResourceRequested += (_, args) =>
        {
            args.Request.Headers.SetHeader("Authorization", $"{ApiAccessToken.Scheme} {token}");
        };

        core.NavigationStarting += (_, args) =>
        {
            if (WebViewNavigation.IsAllowed(args.Uri, _allowDevLocal))
                return;

            args.Cancel = true;
            if (WebViewNavigation.TryGetExternalBrowserUrl(args.Uri, out var external))
                OpenInBrowser(external);
        };
        core.NewWindowRequested += (_, args) =>
        {
            args.Handled = true;
            if (WebViewNavigation.TryGetExternalBrowserUrl(args.Uri, out var external))
                OpenInBrowser(external);
        };
        core.WebMessageReceived += OnWebMessageReceived;
        Vista.Source = new Uri(startUrl!);
    }

    private void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!WebViewNavigation.IsAllowed(e.Source, _allowDevLocal))
            return;

        var message = e.TryGetWebMessageAsString();
        if (string.Equals(message, "quit-for-update", StringComparison.Ordinal))
        {
            if (!WebViewNavigation.IsQuitOrigin(e.Source, _allowDevLocal))
                return;

            Application.Current.Shutdown();
            return;
        }

        if (_brandStore is not null)
        {
            if (string.Equals(message, "brain-mode:on", StringComparison.Ordinal))
            {
                BrandIcons.Apply(this, _brandStore, brainMode: true);
                return;
            }

            if (string.Equals(message, "brain-mode:off", StringComparison.Ordinal))
            {
                BrandIcons.Apply(this, _brandStore, brainMode: false);
                return;
            }
        }

        if (string.Equals(message, "pick-folder", StringComparison.Ordinal))
        {
            PickFolder();
            return;
        }

        if (TryReadTypedPath(message, "reveal-file", out var revealPath))
        {
            RevealInExplorer(revealPath);
            return;
        }

        if (TryReadTypedPath(message, "open-file", out var path))
            OpenMediaFile(path);
    }

    private void PickFolder()
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Explorador de archivos"
        };

        if (dialog.ShowDialog(this) == true && !string.IsNullOrWhiteSpace(dialog.FolderName))
        {
            var payload = JsonSerializer.Serialize(new
            {
                type = "folder-picked",
                path = dialog.FolderName
            });
            Vista.CoreWebView2.PostWebMessageAsJson(payload);
        }
    }

    private static bool TryReadTypedPath(string message, string expectedType, out string path)
    {
        path = string.Empty;
        if (string.IsNullOrWhiteSpace(message) || !message.TrimStart().StartsWith('{'))
            return false;

        try
        {
            using var doc = JsonDocument.Parse(message);
            if (!doc.RootElement.TryGetProperty("type", out var type) ||
                !string.Equals(type.GetString(), expectedType, StringComparison.Ordinal))
                return false;
            if (!doc.RootElement.TryGetProperty("path", out var pathElement))
                return false;
            path = pathElement.GetString() ?? string.Empty;
            return !string.IsNullOrWhiteSpace(path);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static void RevealInExplorer(string path)
    {
        if (MediaAccessGate.IsDevicePath(path))
            return;

        string full;
        try
        {
            full = FolderExplorer.NormalizePath(path);
        }
        catch (ArgumentException)
        {
            return;
        }

        if (!File.Exists(full) && !Directory.Exists(full))
            return;

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = "/select,\"" + full + "\"",
                UseShellExecute = true
            });
        }
        catch
        {
            // Si el Explorador no arranca, el visor sigue abierto.
        }
    }

    private static void OpenInBrowser(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch
        {
            // Si Windows no tiene navegador asociado, el pie sigue en su lugar.
        }
    }

    private static void OpenMediaFile(string path)
    {
        if (MediaAccessGate.IsDevicePath(path))
            return;

        string full;
        try
        {
            full = FolderExplorer.NormalizePath(path);
        }
        catch (ArgumentException)
        {
            return;
        }

        if (!MediaTypes.TryGetKind(full, out _))
            return;

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = full,
                UseShellExecute = true
            });
        }
        catch
        {
            // El visor sigue abierto si Windows no tiene con qué abrir el archivo.
        }
    }

    private static void IssueLoopbackCookie(CoreWebView2 core, string token)
    {
        var cookie = core.CookieManager.CreateCookie(ApiAccessToken.CookieName, token, "127.0.0.1", "/");
        cookie.SameSite = CoreWebView2CookieSameSiteKind.Strict;
        cookie.IsHttpOnly = true;
        cookie.IsSecure = false;
        cookie.Expires = DateTime.UtcNow.AddDays(30);
        core.CookieManager.AddOrUpdateCookie(cookie);
    }

    private static string TokenScript(string token) =>
        $$"""
        (() => {
          const host = location.hostname;
          if (host !== "companion.local" && host !== "localhost" && host !== "127.0.0.1") return;
          window.__COMPANION_TOKEN = "{{token}}";
        })();
        """;

    private static string? FindStaticExportDirectory()
    {
        var directOut = Path.Combine(AppContext.BaseDirectory, "out");
        if (Directory.Exists(directOut))
            return directOut;

        try
        {
            var repoRoot = RepoRoot.Find(AppContext.BaseDirectory);
            var repoOut = Path.Combine(repoRoot, "frontend", "out");
            if (Directory.Exists(repoOut))
                return repoOut;
        }
        catch
        {
            // Ignore when running outside repository layout
        }

        return null;
    }
}
