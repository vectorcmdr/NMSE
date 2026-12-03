using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using NMSE.Core;
using NMSE.Models;

namespace NMSE.Config;

/// <summary>
/// Application configuration manager.
/// Manages app settings, window state, and user preferences via JSON config file.
/// </summary>
public class AppConfig
{
    private const string ConfigFileName = "NMSE.conf";
    private static AppConfig? _instance;
    private readonly Dictionary<string, string> _properties = new();
    private string? _configPath;

    public static AppConfig Instance => _instance ??= new AppConfig();

    /// <summary>Maximum number of recent directories to store in the MRU list.</summary>
    public const int MaxRecentDirectories = 5;

    public string? LastDirectory
    {
        get => GetProperty("LastDirectory");
        set => SetProperty("LastDirectory", value);
    }

    /// <summary>
    /// Gets or sets the persisted width of the base-list pane in the Bases panel.
    /// </summary>
    public int BaseListWidth
    {
        get => int.TryParse(GetProperty("BaseListWidth"), NumberStyles.Integer,
            CultureInfo.InvariantCulture, out int width) ? width : 500;
        set => SetProperty("BaseListWidth", value.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Gets or sets whether temporary and legacy bases are shown in the base list.
    /// Defaults to true so every PersistentPlayerBases entry is visible.
    /// </summary>
    public bool BaseListShowHidden
    {
        get => !string.Equals(GetProperty("BaseListShowHidden"), "false", StringComparison.OrdinalIgnoreCase);
        set => SetProperty("BaseListShowHidden", value ? "true" : "false");
    }

    /// <summary>
    /// Gets or sets whether empty locked pet slots are shown in the companion panel.
    /// Defaults to true; occupied locked slots are always shown regardless of this setting.
    /// </summary>
    public bool CompanionShowLockedSlots
    {
        get => !string.Equals(GetProperty("CompanionShowLockedSlots"), "false", StringComparison.OrdinalIgnoreCase);
        set => SetProperty("CompanionShowLockedSlots", value ? "true" : "false");
    }

    /// <summary>
    /// Gets or sets the recent directories MRU list, stored as pipe-separated paths.
    /// </summary>
    public List<string> RecentDirectories
    {
        get
        {
            var raw = GetProperty("RecentDirectories");
            if (string.IsNullOrEmpty(raw)) return new List<string>();
            return raw.Split('|', StringSplitOptions.RemoveEmptyEntries).ToList();
        }
        set
        {
            if (value is null || value.Count == 0)
                SetProperty("RecentDirectories", null);
            else
                SetProperty("RecentDirectories", string.Join("|", value));
        }
    }

    /// <summary>
    /// Adds a directory to the recent directories MRU list.
    /// Moves it to the front if already present, trims to <see cref="MaxRecentDirectories"/>,
    /// and ensures <paramref name="defaultDir"/> (if provided) is always present.
    /// </summary>
    /// <param name="directory">The directory to add/promote to the front.</param>
    /// <param name="defaultDir">The OS-detected default save directory (always kept in the list).</param>
    public void AddRecentDirectory(string directory, string? defaultDir = null)
    {
        var list = RecentDirectories;

        // Remove existing entry (case-insensitive on Windows, case-sensitive elsewhere)
        list.RemoveAll(d => string.Equals(d, directory, PathComparison));

        // Insert at front (most recent)
        list.Insert(0, directory);

        // Ensure default directory is always in the list
        if (!string.IsNullOrEmpty(defaultDir) &&
            !list.Any(d => string.Equals(d, defaultDir, PathComparison)))
        {
            list.Add(defaultDir);
        }

        // Trim to max size, but never evict the default directory
        while (list.Count > MaxRecentDirectories)
        {
            int removeIdx = list.FindLastIndex(d => !string.Equals(d, defaultDir, PathComparison));
            if (removeIdx >= 0)
                list.RemoveAt(removeIdx);
            else
                break; // Only default entries remain
        }

        RecentDirectories = list;
        LastDirectory = directory;
    }

    private static StringComparison PathComparison =>
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    public string? Theme
    {
        get => GetProperty("Theme");
        set => SetProperty("Theme", value);
    }

    /// <summary>
    /// Last selected BCP 47 language tag (e.g. "en-GB", "ja-JP").
    /// Defaults to "en-GB" if not set.
    /// </summary>
    /// <summary>
    /// User-configured backup directory path, or null to use the default
    /// (EXE-relative "Save Backups" with TEMP fallback).
    /// </summary>
    public string? BackupDirectory
    {
        get => GetProperty("BackupDirectory");
        set => SetProperty("BackupDirectory", value);
    }

    /// <summary>
    /// Gets or sets the recent backup directories MRU list, stored as pipe-separated paths.
    /// </summary>
    public List<string> RecentBackupDirectories
    {
        get
        {
            var raw = GetProperty("RecentBackupDirectories");
            if (string.IsNullOrEmpty(raw)) return new List<string>();
            return raw.Split('|', StringSplitOptions.RemoveEmptyEntries).ToList();
        }
        set
        {
            if (value is null || value.Count == 0)
                SetProperty("RecentBackupDirectories", null);
            else
                SetProperty("RecentBackupDirectories", string.Join("|", value));
        }
    }

    /// <summary>
    /// Adds a backup directory to the recent backup directories MRU list.
    /// </summary>
    public void AddRecentBackupDirectory(string directory)
    {
        var list = RecentBackupDirectories;
        list.RemoveAll(d => string.Equals(d, directory, PathComparison));
        list.Insert(0, directory);
        while (list.Count > MaxRecentDirectories)
            list.RemoveAt(list.Count - 1);
        RecentBackupDirectories = list;
        BackupDirectory = directory;
    }

    public string Language
    {
        get => GetProperty("Language") ?? "en-GB";
        set => SetProperty("Language", value);
    }

    public int MainFrameX
    {
        get => int.TryParse(GetProperty("MainFrame.X"), out int v) ? v : 100;
        set => SetProperty("MainFrame.X", value.ToString(CultureInfo.InvariantCulture));
    }

    public int MainFrameY
    {
        get => int.TryParse(GetProperty("MainFrame.Y"), out int v) ? v : 100;
        set => SetProperty("MainFrame.Y", value.ToString(CultureInfo.InvariantCulture));
    }

    public int MainFrameWidth
    {
        get => int.TryParse(GetProperty("MainFrame.Width"), out int v) ? v : 1200;
        set => SetProperty("MainFrame.Width", value.ToString(CultureInfo.InvariantCulture));
    }

    public int MainFrameHeight
    {
        get => int.TryParse(GetProperty("MainFrame.Height"), out int v) ? v : 800;
        set => SetProperty("MainFrame.Height", value.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Raw JSON Editor view mode: "tree", "text" or "split".</summary>
    public string RawJsonViewMode
    {
        get => GetProperty("RawJson.ViewMode") ?? "tree";
        set => SetProperty("RawJson.ViewMode", value);
    }

    /// <summary>True when the Raw JSON Editor split view should restore Isolate Node.</summary>
    public bool RawJsonIsolateNode
    {
        get => string.Equals(GetProperty("RawJson.IsolateNode"), "true", StringComparison.OrdinalIgnoreCase);
        set => SetProperty("RawJson.IsolateNode", value ? "true" : "false");
    }

    /// <summary>
    /// Gets the named Raw JSON Editor bookmarks stored for a save or account scope.
    /// Malformed stored values are ignored.
    /// </summary>
    /// <param name="documentScope">The scope key, for example <c>save-0123456789abcdef</c>.</param>
    public List<RawJsonBookmark> GetRawJsonBookmarks(string documentScope)
    {
        string? raw = GetProperty(BuildRawJsonBookmarksPropertyKey(documentScope));
        return RawJsonBookmarksLogic.Parse(raw);
    }

    /// <summary>
    /// Stores the named Raw JSON Editor bookmarks for a save or account scope.
    /// An empty list removes the stored value.
    /// </summary>
    /// <param name="documentScope">The scope key, for example <c>save-0123456789abcdef</c>.</param>
    /// <param name="bookmarks">The bookmarks to store.</param>
    public void SetRawJsonBookmarks(string documentScope, IEnumerable<RawJsonBookmark> bookmarks)
    {
        var list = bookmarks.ToList();
        string value = RawJsonBookmarksLogic.Serialize(list);
        SetProperty(
            BuildRawJsonBookmarksPropertyKey(documentScope),
            list.Count == 0 || value == "[]" ? null : value);
    }

    /// <summary>Save-file watching mode: "prompt", "auto" or "ignore".</summary>
    public string ExternalChangeMode
    {
        get => GetProperty("ExternalChangeMode") ?? "prompt";
        set => SetProperty("ExternalChangeMode", value);
    }

    public static string BuildSaveScopeKey(string? saveFilePath)
    {
        if (string.IsNullOrWhiteSpace(saveFilePath))
            return "unknown";

        string normalized;
        try
        {
            normalized = Path.GetFullPath(saveFilePath).Trim();
        }
        catch
        {
            normalized = saveFilePath.Trim();
        }

        if (OperatingSystem.IsWindows())
            normalized = normalized.ToLowerInvariant();

        byte[] data = Encoding.UTF8.GetBytes(normalized);
        byte[] hash = SHA256.HashData(data);
        return Convert.ToHexString(hash[..8]).ToLowerInvariant();
    }

    private static string BuildPinnedSlotsPropertyKey(string saveScopeKey, string inventoryKey)
        => $"PinnedSlots.{saveScopeKey}.{inventoryKey}";

    private static string BuildRawJsonBookmarksPropertyKey(string documentScope)
        => $"RawJson.Bookmarks.{documentScope}";

    public HashSet<(int x, int y)> GetPinnedSlots(string saveScopeKey, string inventoryKey)
    {
        var result = new HashSet<(int x, int y)>();
        string? raw = GetProperty(BuildPinnedSlotsPropertyKey(saveScopeKey, inventoryKey));
        if (string.IsNullOrWhiteSpace(raw))
            return result;

        var entries = raw.Split(';', StringSplitOptions.RemoveEmptyEntries);
        foreach (var entry in entries)
        {
            var parts = entry.Split(',', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2)
                continue;

            if (int.TryParse(parts[0], out int x) && int.TryParse(parts[1], out int y))
                result.Add((x, y));
        }

        return result;
    }

    public void SetPinnedSlots(string saveScopeKey, string inventoryKey, IEnumerable<(int x, int y)> pinnedSlots)
    {
        string key = BuildPinnedSlotsPropertyKey(saveScopeKey, inventoryKey);
        string value = string.Join(";",
            pinnedSlots
                .Distinct()
                .OrderBy(p => p.y)
                .ThenBy(p => p.x)
                .Select(p => $"{p.x},{p.y}"));

        SetProperty(key, string.IsNullOrEmpty(value) ? null : value);
    }

    /// <summary>Creates the config directory and loads settings from disk if available.</summary>
    /// <remarks>
    /// On Windows the configuration file is stored alongside the application executable so
    /// it survives application updates. On Linux, and in the read-only AppImage mount, it
    /// is stored in the user's config directory instead. <c>NMSE_CONFIG_PATH</c> can override
    /// the path (the AppImage launcher sets it). A one-time migration from the old
    /// <c>%AppData%\NMSE\NMSE.conf</c> location is performed when possible.
    /// </remarks>
    public void Initialize()
    {
        string configPath = ResolveConfigPath();
        _configPath = configPath;

        // One-time migration: copy a legacy config to the resolved location when
        // the new path does not exist yet.
        if (!File.Exists(configPath))
            TryMigrateLegacyConfig();

        EnsureConfigDirectory(configPath);

        if (File.Exists(configPath))
            Load();
    }

    /// <summary>
    /// Resolves the writable config path. AppImage and native Linux runs use the user's
    /// config directory because the AppImage mount is read-only.
    /// </summary>
    private static string ResolveConfigPath()
    {
        string? overridePath = Environment.GetEnvironmentVariable("NMSE_CONFIG_PATH");
        if (!string.IsNullOrWhiteSpace(overridePath))
        {
            try { return Path.GetFullPath(overridePath.Trim()); }
            catch { /* fall through to the default */ }
        }

        bool isAppImage = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NMSE_APPIMAGE"))
            || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("APPDIR"));
        if (isAppImage || !OperatingSystem.IsWindows())
        {
            string userConfigRoot = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrWhiteSpace(userConfigRoot))
            {
                userConfigRoot = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    ".config");
            }
            return Path.Combine(userConfigRoot, "NMSE", ConfigFileName);
        }

        return Path.Combine(AppContext.BaseDirectory, ConfigFileName);
    }

    /// <summary>Copies a legacy config to the resolved location when possible.</summary>
    private void TryMigrateLegacyConfig()
    {
        if (string.IsNullOrEmpty(_configPath)) return;
        string targetPath = _configPath;

        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string[] candidates =
        [
            Path.Combine(appData, "NMSE", ConfigFileName),
            Path.Combine(AppContext.BaseDirectory, ConfigFileName),
        ];

        foreach (string candidate in candidates)
        {
            try
            {
                if (string.Equals(candidate, targetPath, PathComparison) ||
                    !File.Exists(candidate))
                    continue;

                EnsureConfigDirectory(targetPath);
                File.Copy(candidate, targetPath, overwrite: false);
                return;
            }
            catch
            {
                // Migration is best-effort; start fresh if it fails.
            }
        }
    }

    /// <summary>Creates the parent directory of the config file when needed.</summary>
    private static void EnsureConfigDirectory(string path)
    {
        try
        {
            string? directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to create config directory: {ex.Message}");
        }
    }

    public string? GetProperty(string key) =>
        _properties.GetValueOrDefault(key);

    /// <summary>Returns stored properties whose key starts with the given prefix.</summary>
    public IEnumerable<KeyValuePair<string, string>> GetProperties(string prefix) =>
        _properties.Where(kv => kv.Key.StartsWith(prefix, StringComparison.Ordinal)).ToList();

    /// <summary>
    /// Removes all properties whose key starts with the given prefix.
    /// Returns the number of properties removed.
    /// </summary>
    public int RemoveProperties(string prefix)
    {
        var keys = _properties.Keys
            .Where(key => key.StartsWith(prefix, StringComparison.Ordinal))
            .ToList();
        foreach (string key in keys)
            _properties.Remove(key);
        return keys.Count;
    }

    /// <summary>Sets or removes a configuration property by key.</summary>
    public void SetProperty(string key, string? value)
    {
        if (value is null)
            _properties.Remove(key);
        else
            _properties[key] = value;
    }

    /// <summary>Loads configuration properties from the JSON config file on disk.</summary>
    public void Load()
    {
        if (_configPath is null || !File.Exists(_configPath)) return;

        try
        {
            var json = File.ReadAllText(_configPath);
            var obj = JsonObject.Parse(json);
            foreach (var name in obj.Names())
            {
                var value = obj.Get(name);
                if (value is not null)
                    _properties[name] = value.ToString()!;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load config: {ex.Message}");
        }
    }

    /// <summary>Persists the current configuration properties to the JSON config file.</summary>
    public void Save()
    {
        if (_configPath is null) return;

        try
        {
            EnsureConfigDirectory(_configPath);
            var obj = new JsonObject();
            foreach (var kvp in _properties.OrderBy(k => k.Key))
                obj.Add(kvp.Key, kvp.Value);
            File.WriteAllText(_configPath, obj.ToFormattedString());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to save config: {ex.Message}");
        }
    }
}
