using AnchorFeeds;
using AnchorFeeds.Models;
using AnchorFeeds.Services;
using Xunit;
using YamlDotNet.Serialization;

namespace AnchorFeeds.Tests;

public sealed class SkinDefaultThemeTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "AnchorFeedsSkinThemes", Guid.NewGuid().ToString("N"));

    public SkinDefaultThemeTests()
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
    public void IncludedSkins_DefineNamedDefaultPalettes()
    {
        Assert.Null(SkinCatalog.ClassicSkin.DefaultTheme);
        AssertPalette(SkinCatalog.BroadcastStudioSkin, ThemeCatalog.BroadcastStudioPalette, "#FFE0A03A", "#FFE23B3B");
        AssertPalette(SkinCatalog.ModernGlassSkin, ThemeCatalog.ModernGlassPalette, "#FF5EC8E8", "#FFFF6B7A");
        AssertPalette(SkinCatalog.EditorialDeskSkin, ThemeCatalog.EditorialDeskPalette, "#FFC46A3A", "#FFC0392B");

        Assert.Equal("#FF0E1A2B", ThemeCatalog.EditorialDeskPalette.SidebarBackground);
        Assert.Equal("#FFF6EFE3", ThemeCatalog.EditorialDeskPalette.WindowBackground);
        Assert.Equal("#FFE0A03A", ThemeCatalog.BroadcastStudioPalette.Accent);
        Assert.Equal("#FF4A6274", ThemeCatalog.ModernGlassPalette.WindowBackground);
        Assert.Equal("#FF0B0C0E", ThemeCatalog.BroadcastStudioPalette.WindowBackground);
        Assert.Equal("#FFF6EFE3", ThemeCatalog.EditorialDeskPalette.WindowBackground);

        foreach (var skin in new[] { SkinCatalog.BroadcastStudioSkin, SkinCatalog.ModernGlassSkin, SkinCatalog.EditorialDeskSkin })
        {
            var composed = SkinComposition.Compose(skin.DefaultTheme!, skin.Tokens);
            composed.ValidateLegibility();
        }

        var editorial = SkinComposition.Compose(ThemeCatalog.EditorialDeskPalette, SkinCatalog.EditorialDeskSkin.Tokens);
        Assert.Equal("#FF0E1A2B", editorial.SidebarBackground);
    }

    [Fact]
    public void ThemeChoice_ToString_ReturnsDisplayName()
    {
        var choice = new ThemeChoice(SkinCatalog.BroadcastStudio, "Broadcast Studio");
        Assert.Equal("Broadcast Studio", choice.ToString());
        Assert.Equal(choice.DisplayName, choice.ToString());
    }

    [Fact]
    public void SkinPickerItem_ToString_ReturnsDisplayName()
    {
        var item = new SettingsWindow.SkinPickerItem(SkinCatalog.BroadcastStudio, "Broadcast Studio", "Included");
        Assert.Equal("Broadcast Studio", item.ToString());
        Assert.Equal(item.DisplayName, item.ToString());
    }

    [Fact]
    public void FeedOption_ToString_ReturnsLabel()
    {
        var option = new FeedOption("technology", "Technology & Computing");
        Assert.Equal("Technology & Computing", option.ToString());
        Assert.Equal(option.Label, option.ToString());
    }

    [Fact]
    public void ThemePicker_AutoSelectsSkinDefault_AndFiltersThemeList()
    {
        var picker = new ThemePicker(ThemeCatalog.Dark, SkinCatalog.Classic);

        Assert.Equal(
            [ThemeCatalog.Light, ThemeCatalog.Dark, ThemeCatalog.Charcoal, ThemeCatalog.SystemDesktop],
            picker.GetChoices().Select(choice => choice.Id));

        Assert.Equal(SkinCatalog.BroadcastStudio, picker.SelectSkin(SkinCatalog.BroadcastStudio));
        Assert.Equal("Broadcast Studio", picker.GetChoices()[0].DisplayName);
        Assert.Equal(SkinCatalog.BroadcastStudio, picker.GetChoices()[0].Id);
        Assert.DoesNotContain(picker.GetChoices(), choice => choice.Id == SkinCatalog.ModernGlass);

        Assert.Equal(SkinCatalog.ModernGlass, picker.SelectSkin(SkinCatalog.ModernGlass));
        Assert.Equal("Modern Glass", picker.GetChoices()[0].DisplayName);
        Assert.DoesNotContain(picker.GetChoices(), choice => choice.Id == SkinCatalog.BroadcastStudio);
        Assert.Contains(picker.GetChoices(), choice => choice.Id == SkinCatalog.ModernGlass);

        Assert.Equal(ThemeCatalog.Dark, picker.SelectSkin(SkinCatalog.Classic));
        Assert.DoesNotContain(picker.GetChoices(), choice => choice.DisplayName is "Broadcast Studio" or "Modern Glass" or "Editorial Desk");
        Assert.Equal(
            [ThemeCatalog.Light, ThemeCatalog.Dark, ThemeCatalog.Charcoal, ThemeCatalog.SystemDesktop],
            picker.GetChoices().Select(choice => choice.Id));
    }

    [Theory]
    [InlineData(ThemeCatalog.Light)]
    [InlineData(ThemeCatalog.Dark)]
    [InlineData(ThemeCatalog.Charcoal)]
    [InlineData(ThemeCatalog.SystemDesktop)]
    public void ThemePicker_AllowsStandardOverrideAfterSkinDefault(string overrideTheme)
    {
        var picker = new ThemePicker(ThemeCatalog.Light, SkinCatalog.Classic);
        picker.SelectSkin(SkinCatalog.EditorialDesk);
        Assert.Equal(SkinCatalog.EditorialDesk, picker.CurrentTheme);

        Assert.Equal(overrideTheme, picker.SelectTheme(overrideTheme));
        Assert.Equal(overrideTheme, picker.StandardTheme);
        Assert.Contains(picker.GetChoices(), choice => choice.Id == SkinCatalog.EditorialDesk);
        Assert.Equal(overrideTheme, picker.CurrentTheme);
    }

    [Fact]
    public void AppSettings_PersistsSkinAndThemeAcrossReload()
    {
        var settings = CreateValidSettings();
        settings.AppearanceSkin = SkinCatalog.BroadcastStudio;
        settings.AppearanceTheme = ThemeCatalog.Dark;
        settings.Validate();

        var serializer = new SerializerBuilder().Build();
        var deserializer = new DeserializerBuilder().IgnoreUnmatchedProperties().Build();
        var reloaded = deserializer.Deserialize<AppSettings>(serializer.Serialize(settings));
        reloaded.Validate();

        Assert.Equal(SkinCatalog.BroadcastStudio, reloaded.AppearanceSkin);
        Assert.Equal(ThemeCatalog.Dark, reloaded.AppearanceTheme);

        reloaded.AppearanceTheme = SkinCatalog.BroadcastStudio;
        reloaded.Validate();
        var restoredDefault = deserializer.Deserialize<AppSettings>(serializer.Serialize(reloaded));
        restoredDefault.Validate();
        Assert.Equal(SkinCatalog.BroadcastStudio, restoredDefault.AppearanceSkin);
        Assert.Equal(SkinCatalog.BroadcastStudio, restoredDefault.AppearanceTheme);
    }

    [Fact]
    public void AppSettings_MismatchedSkinTheme_FallsBackToCurrentSkinDefaultOrStandard()
    {
        var settings = CreateValidSettings();
        settings.AppearanceSkin = SkinCatalog.Classic;
        settings.AppearanceTheme = SkinCatalog.BroadcastStudio;
        settings.Validate();
        Assert.Equal(ThemeCatalog.Light, settings.AppearanceTheme);

        settings.AppearanceSkin = SkinCatalog.ModernGlass;
        settings.AppearanceTheme = SkinCatalog.BroadcastStudio;
        settings.Validate();
        Assert.Equal(SkinCatalog.ModernGlass, settings.AppearanceTheme);
    }

    [Fact]
    public void UserSkin_LoadsOptionalDefaultTheme_FromYamlAndJson()
    {
        File.WriteAllText(Path.Combine(_directory, "night-desk.yaml"), """
            id: night-desk
            display_name: Night Desk
            tokens:
              sidebar_style: contrast
            default_theme:
              window_background: "#FF101418"
              sidebar_background: "#FF0B1220"
              surface_background: "#FF1A212B"
              text_primary: "#FFF4F1EA"
              accent: "#FFE0A03A"
              accent_text: "#FF1A1408"
            """);
        File.WriteAllText(Path.Combine(_directory, "paper.json"), """
            {
              "id": "paper",
              "display_name": "Paper Desk",
              "default_theme": {
                "window_background": "#FFF7F1E6",
                "sidebar_background": "#FF0E1A2B",
                "accent": "#FFC46A3A"
              }
            }
            """);

        var discovered = UserSkinService.Discover([_directory]);
        Assert.Empty(discovered.Warnings);
        Assert.Equal(2, discovered.Skins.Count);

        var nightDesk = Assert.Single(discovered.Skins, skin => skin.Id == "night-desk");
        Assert.NotNull(nightDesk.DefaultTheme);
        Assert.Equal("#FF101418", nightDesk.DefaultTheme!.WindowBackground);
        Assert.Equal("#FF0B1220", nightDesk.DefaultTheme.SidebarBackground);
        Assert.Equal(ThemeCatalog.LightPalette.Highlight, nightDesk.DefaultTheme.Highlight);
        nightDesk.DefaultTheme.Validate("night-desk");

        var paper = Assert.Single(discovered.Skins, skin => skin.Id == "paper");
        Assert.Equal("Paper Desk", paper.DisplayName);
        Assert.Equal("#FFC46A3A", paper.DefaultTheme!.Accent);

        SkinCatalog.ReplaceUserSkins(discovered.Skins);
        var picker = new ThemePicker(ThemeCatalog.Charcoal, SkinCatalog.Classic);
        Assert.Equal("night-desk", picker.SelectSkin("night-desk"));
        Assert.Equal("Night Desk", picker.GetChoices()[0].DisplayName);

        var resolved = ThemeCatalog.Resolve("night-desk", null);
        Assert.Equal("#FFE0A03A", resolved.Accent);

        var settings = CreateValidSettings();
        settings.AppearanceSkin = "night-desk";
        settings.AppearanceTheme = "night-desk";
        settings.Validate();
        Assert.Equal("night-desk", settings.AppearanceTheme);
    }

    [Fact]
    public void UserSkin_InvalidDefaultTheme_IsSkipped()
    {
        File.WriteAllText(Path.Combine(_directory, "broken.yaml"), """
            id: broken-theme
            display_name: Broken Theme
            default_theme:
              accent: blue
            """);

        var result = UserSkinService.Discover([_directory]);
        Assert.Empty(result.Skins);
        Assert.Contains(result.Warnings, warning => warning.Contains("broken.yaml", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ThemeCatalog_ResolvesIncludedSkinDefaultPalettes()
    {
        Assert.Equal("#FFE0A03A", ThemeCatalog.Resolve(SkinCatalog.BroadcastStudio, null).Accent);
        Assert.Equal("#FF5EC8E8", ThemeCatalog.Resolve(SkinCatalog.ModernGlass, null).Accent);
        Assert.Equal("#FFC46A3A", ThemeCatalog.Resolve(SkinCatalog.EditorialDesk, null).Accent);
        Assert.True(ThemeCatalog.IsSkinDefaultTheme(SkinCatalog.BroadcastStudio));
        Assert.False(ThemeCatalog.IsSkinDefaultTheme(SkinCatalog.Classic));
        Assert.False(ThemeCatalog.IsStandard(SkinCatalog.BroadcastStudio));
    }

    private static void AssertPalette(SkinDefinition skin, ThemeTokens expected, string accent, string liveIndicator)
    {
        Assert.NotNull(skin.DefaultTheme);
        skin.DefaultTheme!.Validate(skin.Id);
        Assert.Equal(expected.Accent, skin.DefaultTheme.Accent);
        Assert.Equal(accent, skin.DefaultTheme.Accent);
        Assert.Equal(liveIndicator, skin.DefaultTheme.LiveIndicator);
        Assert.Equal(skin.DisplayName, skin.DisplayName);
    }

    private static AppSettings CreateValidSettings() => new()
    {
        FeedSources = [FeedConfiguration.FromLegacyUrl("https://example.com/feed.xml")],
        OutputDirectory = "audio",
        Retention = "12 hours",
        AppearanceTheme = "light"
    };
}
