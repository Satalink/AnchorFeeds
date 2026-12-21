using YamlDotNet.Serialization;

namespace AnchorFeeds.Models;

public sealed class NamedTheme
{
    [YamlMember(Alias = "name")]
    public string Name { get; set; } = string.Empty;

    [YamlMember(Alias = "palette")]
    public ThemeTokens Palette { get; set; } = new();

    public NamedTheme Clone() => new() { Name = Name, Palette = Palette.Clone() };
}
