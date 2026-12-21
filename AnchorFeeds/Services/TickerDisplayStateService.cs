using System.Text.Json;
using AnchorFeeds.Models;

namespace AnchorFeeds.Services;

public sealed class TickerDisplayStateService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private readonly object _sync = new();
    private readonly string _statePath;
    private readonly Dictionary<string, int> _counts = new(StringComparer.OrdinalIgnoreCase);

    public TickerDisplayStateService()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "anchorfeeds",
            "ticker-display-state.json"))
    {
    }

    public TickerDisplayStateService(string statePath)
    {
        _statePath = statePath;
        var directory = Path.GetDirectoryName(_statePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        Load();
    }

    public int GetCount(string filePath)
    {
        lock (_sync)
        {
            return _counts.TryGetValue(Normalize(filePath), out var count) ? count : 0;
        }
    }

    public int RecordDisplay(string filePath)
    {
        lock (_sync)
        {
            var key = Normalize(filePath);
            _counts.TryGetValue(key, out var count);
            count++;
            _counts[key] = count;
            Save();
            return count;
        }
    }

    public void Reset(string filePath)
    {
        lock (_sync)
        {
            if (_counts.Remove(Normalize(filePath)))
            {
                Save();
            }
        }
    }

    public bool ShouldShowOnTicker(string filePath, TickerSettings settings)
    {
        if (!settings.HideAfterDisplays)
        {
            return true;
        }

        return GetCount(filePath) < settings.HideAfterDisplayCount;
    }

    public void Prune(IEnumerable<string> existingFilePaths)
    {
        lock (_sync)
        {
            var existing = existingFilePaths
                .Select(Normalize)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var removed = _counts.Keys.Where(path => !existing.Contains(path)).ToList();
            if (removed.Count == 0)
            {
                return;
            }

            foreach (var path in removed)
            {
                _counts.Remove(path);
            }

            Save();
        }
    }

    private void Load()
    {
        if (!File.Exists(_statePath))
        {
            return;
        }

        var state = JsonSerializer.Deserialize<TickerDisplayState>(File.ReadAllText(_statePath), JsonOptions)
            ?? throw new InvalidDataException($"Could not read ticker display state from {_statePath}.");
        foreach (var (path, count) in state.Counts)
        {
            if (string.IsNullOrWhiteSpace(path) || count <= 0)
            {
                continue;
            }

            _counts[Normalize(path)] = count;
        }
    }

    private void Save()
    {
        var tempPath = $"{_statePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            var state = new TickerDisplayState
            {
                Counts = _counts.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase)
            };
            File.WriteAllText(tempPath, JsonSerializer.Serialize(state, JsonOptions));
            File.Move(tempPath, _statePath, true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    private static string Normalize(string filePath) => Path.GetFullPath(filePath);

    private sealed class TickerDisplayState
    {
        public Dictionary<string, int> Counts { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }
}
