using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace ShiYing.Windows;

internal sealed class AppSettings
{
    public string SaveDirectory { get; set; } = "";
    public string Quality { get; set; } = "best";
}

internal static class AppPaths
{
    public static string Directory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ShiYing");

    public static string SettingsFile => Path.Combine(Directory, "settings.json");
    public static string RecentFile => Path.Combine(Directory, "recent.json");

    public static string DefaultSaveDirectory()
    {
        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (!string.IsNullOrEmpty(desktop)) return desktop;
        string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return Path.Combine(profile, "Desktop");
    }
}

internal static class SettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(AppPaths.SettingsFile))
            {
                var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(AppPaths.SettingsFile), Options);
                if (settings is not null) return settings;
            }
        }
        catch
        {
        }
        return new AppSettings();
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            System.IO.Directory.CreateDirectory(AppPaths.Directory);
            WriteAtomic(AppPaths.SettingsFile, JsonSerializer.Serialize(settings, Options));
        }
        catch
        {
        }
    }

    internal static void WriteAtomic(string path, string content)
    {
        string temp = path + ".tmp";
        File.WriteAllText(temp, content, new UTF8Encoding(false));
        File.Move(temp, path, overwrite: true);
    }
}

internal sealed class RecentRecord
{
    public string File { get; set; } = "";
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public string AwemeId { get; set; } = "";
    public int Width { get; set; }
    public int Height { get; set; }
    public string Resolution { get; set; } = "";
    public string Codec { get; set; } = "";
    public string GearName { get; set; } = "";
    public long SizeBytes { get; set; }
    public string DownloadedAt { get; set; } = "";
    public string Quality { get; set; } = "";
    public string CoverURL { get; set; } = "";
    public string DurationText { get; set; } = "";
}

internal sealed class RecentStore
{
    public const int Capacity = 8;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly List<RecentRecord> _items = new();

    public IReadOnlyList<RecentRecord> Items => _items;

    public static RecentStore Load()
    {
        var store = new RecentStore();
        try
        {
            if (File.Exists(AppPaths.RecentFile))
            {
                var items = JsonSerializer.Deserialize<List<RecentRecord>>(File.ReadAllText(AppPaths.RecentFile), Options);
                if (items is not null)
                {
                    foreach (var item in items)
                    {
                        if (item is null || string.IsNullOrWhiteSpace(item.File)) continue;
                        store._items.Add(item);
                        if (store._items.Count >= Capacity) break;
                    }
                }
            }
        }
        catch
        {
            store._items.Clear();
        }
        return store;
    }

    public void Save()
    {
        try
        {
            System.IO.Directory.CreateDirectory(AppPaths.Directory);
            SettingsStore.WriteAtomic(AppPaths.RecentFile, JsonSerializer.Serialize(_items, Options));
        }
        catch
        {
        }
    }

    public void Add(RecentRecord record)
    {
        _items.RemoveAll(r => string.Equals(r.File, record.File, StringComparison.OrdinalIgnoreCase));
        _items.Insert(0, record);
        if (_items.Count > Capacity) _items.RemoveRange(Capacity, _items.Count - Capacity);
        Save();
    }

    public void Clear()
    {
        _items.Clear();
        Save();
    }
}
