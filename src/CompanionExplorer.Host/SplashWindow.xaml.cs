using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using CompanionExplorer.Core;

namespace CompanionExplorer.Host;

public partial class SplashWindow : Window
{
    public SplashWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var brandId = Environment.GetEnvironmentVariable("COMPANION_BRAND");
        try
        {
            var store = BrandStore.Load(AppContext.BaseDirectory, brandId);
            TitleText.Text = $"Abriendo {store.Current.PreloadTitle}";
            Title = store.Current.WindowTitle;
            BrandIcons.Apply(this, store, brainMode: false);

            var logoPath = store.LogoManualAnimatedPath ?? store.LogoManualPath;
            if (File.Exists(logoPath))
                Logo.Source = LoadBitmap(logoPath);
        }
        catch
        {
            TitleText.Text = "Abriendo Companion";
        }
    }

    private static BitmapImage LoadBitmap(string path)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.UriSource = new Uri(path, UriKind.Absolute);
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }
}