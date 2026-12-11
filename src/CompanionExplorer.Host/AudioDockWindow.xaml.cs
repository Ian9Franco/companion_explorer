using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace CompanionExplorer.Host;

public partial class AudioDockWindow : Window
{
    private Action<string>? _send;
    private ShellDock? _dock;
    private bool _scrubbing;

    public AudioDockWindow()
    {
        InitializeComponent();
        Closing += (_, e) =>
        {
            e.Cancel = true;
            Hide();
        };
    }

    public void Attach(Window main, Action<string> send)
    {
        _send = send;
        _dock = new ShellDock(this, main, DockEdge.Bottom);
    }

    public void ApplyState(JsonElement payload)
    {
        TitleText.Text = payload.TryGetProperty("name", out var name) ? name.GetString() ?? "Audio" : "Audio";
        DetailText.Text = payload.TryGetProperty("detail", out var detail) ? detail.GetString() : "";
        var playing = payload.TryGetProperty("playing", out var flag) && flag.GetBoolean();
        PlayButton.Content = playing ? "❚❚" : "▶";
        if (!_scrubbing && payload.TryGetProperty("progress", out var progress) && progress.TryGetDouble(out var value))
            Seek.Value = Math.Clamp(value, 0, 1000);

        if (!IsVisible)
            Show();
        _dock?.Place();
    }

    public void ApplyTheme(bool brain)
    {
        if (brain)
        {
            Card.Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xFF, 0xFF));
            Card.BorderBrush = new SolidColorBrush(Color.FromRgb(0xC8, 0xD3, 0xE1));
            TitleText.Foreground = new SolidColorBrush(Color.FromRgb(0x1A, 0x22, 0x30));
            DetailText.Foreground = new SolidColorBrush(Color.FromRgb(0x55, 0x61, 0x73));
        }
        else
        {
            Card.Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x1D, 0x1A));
            Card.BorderBrush = new SolidColorBrush(Color.FromRgb(0x3B, 0x39, 0x33));
            TitleText.Foreground = new SolidColorBrush(Color.FromRgb(0xF4, 0xF1, 0xEA));
            DetailText.Foreground = new SolidColorBrush(Color.FromRgb(0xA3, 0x9E, 0x94));
        }
    }

    private void OnToggle(object sender, RoutedEventArgs e) => _send?.Invoke("toggle");
    private void OnPrev(object sender, RoutedEventArgs e) => _send?.Invoke("prev");
    private void OnNext(object sender, RoutedEventArgs e) => _send?.Invoke("next");

    private void OnCloseDock(object sender, RoutedEventArgs e)
    {
        Hide();
        _send?.Invoke("close");
    }

    private void OnSeek(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!IsLoaded || _scrubbing)
            return;
        if (Mouse.LeftButton != MouseButtonState.Pressed)
            return;
        _scrubbing = true;
        _send?.Invoke("seek:" + Math.Round(e.NewValue).ToString(System.Globalization.CultureInfo.InvariantCulture));
        _scrubbing = false;
    }
}
