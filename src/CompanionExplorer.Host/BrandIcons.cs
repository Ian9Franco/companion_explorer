using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using CompanionExplorer.Core;

namespace CompanionExplorer.Host;

internal static class BrandIcons
{
    public static void Apply(Window window, BrandStore store, bool brainMode)
    {
        var path = brainMode ? store.IconBrainPath : store.IconManualPath;
        if (!File.Exists(path))
            return;

        try
        {
            using var stream = File.OpenRead(path);
            var decoder = IconBitmapDecoder.Create(
                stream,
                BitmapCreateOptions.None,
                BitmapCacheOption.OnLoad);
            var frame = decoder.Frames.OrderByDescending(f => f.PixelWidth).FirstOrDefault();
            if (frame is not null)
                window.Icon = frame;
        }
        catch
        {
            // El icono no bloquea la ventana si falla la carga.
        }
    }
}