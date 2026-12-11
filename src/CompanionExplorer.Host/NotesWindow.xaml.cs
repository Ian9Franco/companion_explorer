using System.Windows;
using System.Windows.Media;

namespace CompanionExplorer.Host;

public partial class NotesWindow : Window
{
    private readonly NotesStore _store = new();
    private Action<string>? _open;
    private ShellDock? _dock;

    public NotesWindow()
    {
        InitializeComponent();
        Items.ItemsSource = _store.Items.ToList();
        Closing += (_, e) =>
        {
            e.Cancel = true;
            Hide();
        };
    }

    public void Attach(Window main, Action<string> open)
    {
        _open = open;
        _dock = new ShellDock(this, main, DockEdge.Right);
    }

    public void Toggle()
    {
        if (IsVisible)
        {
            Hide();
            return;
        }

        Show();
        _dock?.Place();
        Activate();
    }

    public void ApplyTheme(bool brain)
    {
        if (brain)
        {
            Card.Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xFF, 0xFF));
            Card.BorderBrush = new SolidColorBrush(Color.FromRgb(0xC8, 0xD3, 0xE1));
            Heading.Foreground = new SolidColorBrush(Color.FromRgb(0x1A, 0x22, 0x30));
            Draft.Background = new SolidColorBrush(Color.FromRgb(0xF7, 0xF4, 0xEE));
            Draft.Foreground = new SolidColorBrush(Color.FromRgb(0x1A, 0x22, 0x30));
            Items.Foreground = new SolidColorBrush(Color.FromRgb(0x1A, 0x22, 0x30));
        }
        else
        {
            Card.Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x1D, 0x1A));
            Card.BorderBrush = new SolidColorBrush(Color.FromRgb(0x3B, 0x39, 0x33));
            Heading.Foreground = new SolidColorBrush(Color.FromRgb(0xF4, 0xF1, 0xEA));
            Draft.Background = new SolidColorBrush(Color.FromRgb(0x16, 0x16, 0x14));
            Draft.Foreground = new SolidColorBrush(Color.FromRgb(0xF4, 0xF1, 0xEA));
            Items.Foreground = new SolidColorBrush(Color.FromRgb(0xF4, 0xF1, 0xEA));
        }
    }

    private void Refresh() => Items.ItemsSource = _store.Items.ToList();

    private void OnHide(object sender, RoutedEventArgs e) => Hide();

    private void OnAdd(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(Draft.Text))
            return;
        _store.Add(Draft.Text);
        Draft.Clear();
        Refresh();
    }

    private void OnPaste(object sender, RoutedEventArgs e)
    {
        if (!Clipboard.ContainsText())
            return;
        _store.Add(Clipboard.GetText());
        Refresh();
    }

    private void OnOpen(object sender, RoutedEventArgs e)
    {
        if (Items.SelectedItem is not NoteItem item)
            return;
        if (item.Kind == "path")
            _open?.Invoke(item.Text);
        else
            Clipboard.SetText(item.Text);
    }

    private void OnRemove(object sender, RoutedEventArgs e)
    {
        if (Items.SelectedItem is not NoteItem item)
            return;
        _store.Remove(item.Id);
        Refresh();
    }

    private void OnUp(object sender, RoutedEventArgs e)
    {
        if (Items.SelectedItem is not NoteItem item)
            return;
        _store.Move(item.Id, -1);
        Refresh();
        Items.SelectedItem = _store.Items.FirstOrDefault(entry => entry.Id == item.Id);
    }
}
