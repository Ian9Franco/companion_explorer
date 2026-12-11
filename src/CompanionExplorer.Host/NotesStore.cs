using System.IO;
using System.Text.Json;
using CompanionExplorer.Core;

namespace CompanionExplorer.Host;

public sealed class NoteItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Kind { get; set; } = "note";
    public string Text { get; set; } = "";
}

public sealed class NotesStore
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private readonly string _path;
    private readonly List<NoteItem> _items = [];

    public NotesStore()
    {
        var dir = AppDataPaths.Resolve();
        Directory.CreateDirectory(dir);
        _path = Path.Combine(dir, "notes.json");
        Load();
    }

    public IReadOnlyList<NoteItem> Items => _items;

    public void Add(string raw)
    {
        foreach (var line in raw.Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var text = line.Trim().Trim('"');
            if (text.Length == 0)
                continue;
            _items.Insert(0, new NoteItem
            {
                Kind = LooksLikePath(text) ? "path" : "note",
                Text = text
            });
        }
        Save();
    }

    public void Remove(string id)
    {
        _items.RemoveAll(item => item.Id == id);
        Save();
    }

    public void Move(string id, int delta)
    {
        var index = _items.FindIndex(item => item.Id == id);
        var next = index + delta;
        if (index < 0 || next < 0 || next >= _items.Count)
            return;
        (_items[index], _items[next]) = (_items[next], _items[index]);
        Save();
    }

    public static bool LooksLikePath(string text)
    {
        if (text.StartsWith("\\\\", StringComparison.Ordinal))
            return true;
        if (text.Length >= 3 && char.IsLetter(text[0]) && text[1] == ':' && (text[2] == '\\' || text[2] == '/'))
            return true;
        return text.StartsWith('/') && !text.Contains(' ');
    }

    private void Load()
    {
        if (!File.Exists(_path))
            return;
        try
        {
            var items = JsonSerializer.Deserialize<List<NoteItem>>(File.ReadAllText(_path), Json);
            if (items is null)
                return;
            _items.AddRange(items.Where(item => !string.IsNullOrWhiteSpace(item.Text)));
        }
        catch
        {
            // Un archivo dañado no borra lo que el usuario pegue después.
        }
    }

    private void Save()
    {
        File.WriteAllText(_path, JsonSerializer.Serialize(_items, Json));
    }
}
