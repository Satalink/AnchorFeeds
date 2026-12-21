using System.ComponentModel;
using System.Text.RegularExpressions;

namespace AnchorFeeds.Models;

internal sealed class ThemePaletteEditor
{
    public ThemePaletteEditor(ThemeTokens palette)
    {
        palette.Validate("theme");
        Entries = palette.ToDictionary()
            .Select(pair => new ThemeColorEntry(pair.Key, pair.Value))
            .ToList();
    }

    public IReadOnlyList<ThemeColorEntry> Entries { get; }

    public ThemeTokens CreatePalette()
    {
        var palette = new ThemeTokens();
        foreach (var entry in Entries)
        {
            typeof(ThemeTokens).GetProperty(entry.Name)!.SetValue(palette, entry.Value.Trim());
        }

        palette.Validate("custom_theme");
        return palette;
    }
}

internal sealed class ThemeColorEntry : INotifyPropertyChanged
{
    private string _value;

    public ThemeColorEntry(string name, string value)
    {
        Name = name;
        Label = Regex.Replace(name, "([a-z])([A-Z])", "$1 $2");
        _value = value;
    }

    public string Name { get; }
    public string Label { get; }
    public string Value
    {
        get => _value;
        set
        {
            if (_value == value)
                return;
            _value = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
