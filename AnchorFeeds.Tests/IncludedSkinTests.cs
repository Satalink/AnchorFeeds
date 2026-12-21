using AnchorFeeds.Models;
using AnchorFeeds.Services;
using Xunit;

namespace AnchorFeeds.Tests;

public sealed class IncludedSkinTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "AnchorFeedsIncludedSkins", Guid.NewGuid().ToString("N"));

    public IncludedSkinTests()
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
    public void SkinCatalog_RegistersFourIncludedSkins()
    {
        var builtIn = SkinCatalog.Registered.Where(skin => skin.IsBuiltIn).ToList();
        Assert.Equal(
            [SkinCatalog.Classic, SkinCatalog.BroadcastStudio, SkinCatalog.ModernGlass, SkinCatalog.EditorialDesk],
            builtIn.Select(skin => skin.Id));
        Assert.Equal("Classic", SkinCatalog.Resolve(SkinCatalog.Classic).DisplayName);
        Assert.Equal("Broadcast Studio", SkinCatalog.Resolve(SkinCatalog.BroadcastStudio).DisplayName);
        Assert.Equal("Modern Glass", SkinCatalog.Resolve(SkinCatalog.ModernGlass).DisplayName);
        Assert.Equal("Editorial Desk", SkinCatalog.Resolve(SkinCatalog.EditorialDesk).DisplayName);

        foreach (var skin in builtIn)
        {
            skin.Tokens.Validate(skin.Id);
            Assert.DoesNotContain("#", skin.Tokens.HeadlineFontFamily, StringComparison.Ordinal);
        }

        Assert.True(SkinCatalog.BroadcastStudioSkin.Tokens.ShowOnAirBadge);
        Assert.Equal("broadcast", SkinCatalog.BroadcastStudioSkin.Tokens.PlayerBarStyle);
        Assert.Equal("acrylic", SkinCatalog.ModernGlassSkin.Tokens.BackdropCapability);
        Assert.True(SkinCatalog.ModernGlassSkin.Tokens.UsesGlassMaterial);
        Assert.False(SkinCatalog.BroadcastStudioSkin.Tokens.UsesGlassMaterial);
        Assert.False(SkinCatalog.EditorialDeskSkin.Tokens.UsesGlassMaterial);
        Assert.False(SkinCatalog.ClassicSkin.Tokens.UsesGlassMaterial);
        Assert.Equal("glass", SkinCatalog.ModernGlassSkin.Tokens.PlayerBarStyle);
        Assert.Contains("Georgia", SkinCatalog.EditorialDeskSkin.Tokens.HeadlineFontFamily, StringComparison.Ordinal);
        Assert.Equal("editorial", SkinCatalog.EditorialDeskSkin.Tokens.PlayerBarStyle);
        Assert.Equal("contrast", SkinCatalog.EditorialDeskSkin.Tokens.SidebarStyle);
        Assert.Equal(0, SkinCatalog.ClassicSkin.Tokens.WindowBevelWidth);
        Assert.Equal(25, SkinCatalog.BroadcastStudioSkin.Tokens.WindowBevelWidth);
        Assert.Equal(25, SkinCatalog.ModernGlassSkin.Tokens.WindowBevelWidth);
        Assert.Equal(25, SkinCatalog.EditorialDeskSkin.Tokens.WindowBevelWidth);
        Assert.Equal(SkinCatalog.Classic, SkinCatalog.DefaultSkin);
    }

    [Theory]
    [InlineData(SkinCatalog.Classic)]
    [InlineData(SkinCatalog.BroadcastStudio)]
    [InlineData(SkinCatalog.ModernGlass)]
    [InlineData(SkinCatalog.EditorialDesk)]
    public void IncludedSkin_ComposesWithEveryTheme(string skinId)
    {
        var skin = SkinCatalog.Resolve(skinId);
        foreach (var palette in ThemePalettes())
        {
            var composed = SkinComposition.Compose(palette, skin.Tokens);
            composed.ValidateLegibility();
            Assert.True(composed.BodyContrast >= SkinComposition.MinimumBodyContrast);
            Assert.True(composed.SidebarContrast >= SkinComposition.MinimumSidebarContrast);
        }
    }

    [Theory]
    [InlineData("mica", 19041, true, "translucent")]
    [InlineData("acrylic", 19045, true, "translucent")]
    [InlineData("mica", 22000, true, "mica")]
    [InlineData("acrylic", 22000, true, "mica")]
    [InlineData("acrylic", 22621, true, "acrylic")]
    [InlineData("Mica", 22631, true, "mica")]
    [InlineData("none", 22631, true, "none")]
    [InlineData("mica", 22631, false, "translucent")]
    [InlineData("mica", 0, false, "translucent")]
    public void WindowBackdropPolicy_FallsBackWhenSystemBackdropIsUnavailable(
        string requested,
        int osBuild,
        bool dwmAvailable,
        string expected)
    {
        Assert.Equal(expected, WindowBackdropPolicy.Resolve(requested, osBuild, dwmAvailable));
    }

    [Fact]
    public void WindowBackdropPolicy_MapsEffectiveModesToWindowBackdropType()
    {
        Assert.Equal(WindowBackdropType.Mica, WindowBackdropPolicy.ToBackdropType("mica"));
        Assert.Equal(WindowBackdropType.Acrylic, WindowBackdropPolicy.ToBackdropType("acrylic"));
        Assert.Equal(WindowBackdropType.None, WindowBackdropPolicy.ToBackdropType("translucent"));
        Assert.Equal(WindowBackdropType.None, WindowBackdropPolicy.ToBackdropType("none"));
    }

    [Fact]
    public void UserSkin_CannotReplaceIncludedSkinIds_AndStillLoadsBesideThem()
    {
        File.WriteAllText(Path.Combine(_directory, "broadcast-studio.yaml"), """
            id: broadcast-studio
            display_name: Fake Studio
            tokens:
              backdrop_mode: acrylic
            """);
        File.WriteAllText(Path.Combine(_directory, "paper.yaml"), """
            id: paper
            display_name: Paper
            tokens:
              backdrop_mode: mica
              show_on_air_badge: true
              sidebar_style: contrast
              list_item_style: editorial
              player_bar_style: editorial
              player_title_font_size: 26
            """);

        var discovered = UserSkinService.Discover([_directory]);
        Assert.DoesNotContain(discovered.Skins, skin => SkinCatalog.IsBuiltInId(skin.Id));
        Assert.Contains(discovered.Warnings, warning => warning.Contains("broadcast-studio.yaml", StringComparison.OrdinalIgnoreCase));

        var paper = Assert.Single(discovered.Skins);
        Assert.Equal("paper", paper.Id);
        Assert.Equal("mica", paper.Tokens.BackdropCapability);
        Assert.True(paper.Tokens.ShowOnAirBadge);
        Assert.Equal("contrast", paper.Tokens.SidebarStyle);
        Assert.Equal("editorial", paper.Tokens.ListItemStyle);
        Assert.Equal(26, paper.Tokens.PlayerTitleFontSize);

        SkinCatalog.ReplaceUserSkins(discovered.Skins);
        Assert.Equal(SkinCatalog.BroadcastStudio, SkinCatalog.Resolve(SkinCatalog.BroadcastStudio).Id);
        Assert.True(SkinCatalog.Resolve(SkinCatalog.BroadcastStudio).IsBuiltIn);
        Assert.Equal("paper", SkinCatalog.Resolve("paper").Id);
        Assert.Contains(SkinCatalog.Registered, skin => skin.Id == SkinCatalog.Classic);
        Assert.Contains(SkinCatalog.Registered, skin => skin.Id == SkinCatalog.ModernGlass);
        Assert.Contains(SkinCatalog.Registered, skin => skin.Id == SkinCatalog.EditorialDesk);
    }

    [Fact]
    public void AppSettings_MissingSkin_StillDefaultsToClassic()
    {
        var settings = new AppSettings
        {
            FeedSources = [FeedConfiguration.FromLegacyUrl("https://example.com/feed.xml")],
            OutputDirectory = "audio",
            Retention = "12 hours",
            AppearanceTheme = "dark",
            AppearanceSkin = ""
        };
        settings.Validate();
        Assert.Equal(SkinCatalog.Classic, settings.AppearanceSkin);
    }

    private static IEnumerable<ThemeTokens> ThemePalettes()
    {
        yield return ThemeCatalog.LightPalette;
        yield return ThemeCatalog.DarkPalette;
        yield return ThemeCatalog.CharcoalPalette;
        yield return ThemeCatalog.Resolve(ThemeCatalog.SystemDesktop, null, ThemeCatalog.LightPalette);
        yield return ThemeCatalog.Resolve(ThemeCatalog.SystemDesktop, null, ThemeCatalog.DarkPalette);
        yield return ThemeCatalog.BroadcastStudioPalette;
        yield return ThemeCatalog.ModernGlassPalette;
        yield return ThemeCatalog.EditorialDeskPalette;
    }
}
