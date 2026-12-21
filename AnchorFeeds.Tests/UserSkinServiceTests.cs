using AnchorFeeds.Models;
using AnchorFeeds.Services;
using Xunit;

namespace AnchorFeeds.Tests;

public sealed class UserSkinServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "AnchorFeedsSkinTests", Guid.NewGuid().ToString("N"));

    public UserSkinServiceTests()
    {
        Directory.CreateDirectory(_directory);
        SkinCatalog.ReplaceUserSkins([]);
    }

    public void Dispose()
    {
        SkinCatalog.ReplaceUserSkins([]);
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Discover_LoadsYamlFolderSkin_AndInheritsClassicTokens()
    {
        var skinDirectory = Path.Combine(_directory, "night-desk");
        Directory.CreateDirectory(skinDirectory);
        File.WriteAllText(Path.Combine(skinDirectory, "skin.yaml"), """
            id: night-desk
            display_name: Night Desk
            tokens:
              headline_font_family: Georgia
              card_corner_radius: 12
            """);

        var result = UserSkinService.Discover([_directory]);

        var skin = Assert.Single(result.Skins);
        Assert.Equal("night-desk", skin.Id);
        Assert.Equal("Night Desk", skin.DisplayName);
        Assert.False(skin.IsBuiltIn);
        Assert.Equal("Georgia", skin.Tokens.HeadlineFontFamily);
        Assert.Equal(12, skin.Tokens.CardCornerRadius);
        Assert.Equal(SkinCatalog.ClassicSkin.Tokens.BodyFontFamily, skin.Tokens.BodyFontFamily);
        Assert.Equal(0, skin.Tokens.WindowBevelWidth);
        Assert.Equal(0, skin.Tokens.WindowBevelStrength);
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void Discover_LoadsJsonManifest()
    {
        File.WriteAllText(Path.Combine(_directory, "studio.json"), """
            {
              "id": "studio",
              "display_name": "Studio",
              "tokens": { "title_bar_height": 40, "player_bar_style": "broadcast" }
            }
            """);

        var result = UserSkinService.Discover([_directory]);
        var skin = Assert.Single(result.Skins);
        Assert.Equal("studio", skin.Id);
        Assert.Equal(40, skin.Tokens.TitleBarHeight);
        Assert.Equal("broadcast", skin.Tokens.PlayerBarStyle);
    }

    [Fact]
    public void Discover_SkipsMalformedSkin_AndKeepsValidOnes()
    {
        File.WriteAllText(Path.Combine(_directory, "good.yaml"), """
            id: good-skin
            display_name: Good Skin
            tokens:
              border_thickness: 2
            """);
        File.WriteAllText(Path.Combine(_directory, "broken.yaml"), """
            id: broken-skin
            tokens:
              card_corner_radius: 99
            """);
        File.WriteAllText(Path.Combine(_directory, "markup.yaml"), """
            <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" />
            """);
        File.WriteAllText(Path.Combine(_directory, "ignored.xaml"), "<ResourceDictionary />");

        var result = UserSkinService.Discover([_directory]);

        var skin = Assert.Single(result.Skins);
        Assert.Equal("good-skin", skin.Id);
        Assert.Equal(2, result.Warnings.Count);
        Assert.Contains(result.Warnings, warning => warning.Contains("broken.yaml", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Warnings, warning => warning.Contains("markup.yaml", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Discover_RejectsClassicOverrideAndPathEscape()
    {
        File.WriteAllText(Path.Combine(_directory, "classic.yaml"), """
            id: classic
            display_name: Fake Classic
            """);

        var result = UserSkinService.Discover([_directory]);
        Assert.Empty(result.Skins);
        Assert.Single(result.Warnings);

        var outside = Path.Combine(Path.GetTempPath(), $"outside-skin-{Guid.NewGuid():N}.yaml");
        File.WriteAllText(outside, "id: outside\n");
        try
        {
            var error = Assert.Throws<InvalidDataException>(() => UserSkinService.LoadManifest(outside, _directory));
            Assert.Contains("skins directory", error.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            File.Delete(outside);
        }
    }

    [Fact]
    public void RefreshCatalog_RegistersUserSkinsAlongsideClassic()
    {
        File.WriteAllText(Path.Combine(_directory, "paper.yaml"), """
            id: paper
            display_name: Paper
            """);

        var discovered = UserSkinService.Discover([_directory]);
        SkinCatalog.ReplaceUserSkins(discovered.Skins);

        Assert.Contains(SkinCatalog.Registered, skin => skin.Id == SkinCatalog.Classic);
        Assert.Contains(SkinCatalog.Registered, skin => skin.Id == "paper");
        Assert.Equal("paper", SkinCatalog.Resolve("paper").Id);
        Assert.Equal(SkinCatalog.Classic, SkinCatalog.ResolveOrDefault("gone").Id);
    }

    [Fact]
    public void ResolveSearchDirectories_FollowsPortableAndInstalledConventions()
    {
        var portable = UserSkinService.ResolveSearchDirectories(portableMode: true, _directory);
        var installed = UserSkinService.ResolveSearchDirectories(portableMode: false, _directory);

        Assert.Equal(Path.Combine(_directory, "skins"), portable[0]);
        Assert.Equal(UserSkinService.GetInstalledSkinsDirectory(), portable[1]);
        Assert.Equal(UserSkinService.GetInstalledSkinsDirectory(), installed[0]);
        Assert.Equal(Path.Combine(_directory, "skins"), installed[1]);
    }
}
