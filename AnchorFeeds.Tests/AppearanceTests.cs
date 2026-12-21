using AnchorFeeds.Models;
using AnchorFeeds.Services;
using Xunit;

namespace AnchorFeeds.Tests;

public sealed class AppearanceTests
{
    [Fact]
    public void ThemeCatalog_BuiltInPalettes_ContainValidRequiredTokens()
    {
        foreach (var theme in new[] { ThemeCatalog.Light, ThemeCatalog.Dark, ThemeCatalog.Charcoal })
        {
            var palette = ThemeCatalog.GetBuiltInPalette(theme);
            palette.Validate(theme);
            Assert.Equal(ThemeTokens.RequiredTokenNames.Count, palette.ToDictionary().Count);
            Assert.All(palette.ToDictionary().Values, value => Assert.True(ThemeTokens.IsHexColor(value)));
        }
    }

    [Fact]
    public void ThemeCatalog_CustomPalette_MergesOverLightAndValidates()
    {
        var custom = new ThemeTokens { Accent = "#FF112233", WindowBackground = "#FF010203" };
        var resolved = ThemeCatalog.Resolve(ThemeCatalog.Custom, custom);

        Assert.Equal("#FF112233", resolved.Accent);
        Assert.Equal("#FF010203", resolved.WindowBackground);
        Assert.Equal(ThemeCatalog.LightPalette.SurfaceBackground, resolved.SurfaceBackground);
        resolved.Validate("custom");
    }

    [Fact]
    public void ThemeCatalog_CustomTheme_RequiresPalette()
    {
        var error = Assert.Throws<InvalidDataException>(() => ThemeCatalog.Resolve(ThemeCatalog.Custom, null));
        Assert.Contains("custom_theme", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ThemeTokens_RejectInvalidHex()
    {
        var palette = ThemeCatalog.LightPalette.Clone();
        palette.Accent = "blue";
        var error = Assert.Throws<InvalidDataException>(() => palette.Validate("light"));
        Assert.Contains("accent", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SkinCatalog_ClassicTokens_AreValid()
    {
        var classic = SkinCatalog.Resolve(SkinCatalog.Classic);
        classic.Tokens.Validate(classic.Id);
        Assert.True(classic.IsBuiltIn);
        Assert.Equal("Classic", classic.DisplayName);
    }

    [Fact]
    public void SkinCatalog_UnknownSkin_FallsBackToClassic()
    {
        var resolved = SkinCatalog.ResolveOrDefault("missing-skin");
        Assert.Equal(SkinCatalog.Classic, resolved.Id);
    }

    [Fact]
    public void AppSettings_MissingSkin_DefaultsToClassic()
    {
        var settings = CreateValidSettings();
        settings.AppearanceSkin = " ";
        settings.Validate();
        Assert.Equal(SkinCatalog.DefaultSkin, settings.AppearanceSkin);
        Assert.Equal("light", settings.AppearanceTheme);
    }

    [Theory]
    [InlineData("light")]
    [InlineData("dark")]
    [InlineData("charcoal")]
    [InlineData("system_desktop")]
    public void AppSettings_ExistingThemes_RemainValid(string theme)
    {
        var settings = CreateValidSettings();
        settings.AppearanceTheme = theme;
        settings.Validate();
        Assert.Equal(theme, settings.AppearanceTheme);
    }

    [Fact]
    public void AppSettings_CustomTheme_RequiresPalette()
    {
        var settings = CreateValidSettings();
        settings.AppearanceTheme = "custom";
        var error = Assert.Throws<InvalidDataException>(settings.Validate);
        Assert.Contains("custom_theme", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AppSettings_CustomTheme_AcceptsMergedPalette()
    {
        var settings = CreateValidSettings();
        settings.AppearanceTheme = "custom";
        settings.CustomTheme = ThemeCatalog.DarkPalette.Clone();
        settings.Validate();
        Assert.Equal("custom", settings.AppearanceTheme);
    }

    [Fact]
    public void AppSettings_InvalidSkinId_FallsBackToClassic()
    {
        var settings = CreateValidSettings();
        settings.AppearanceSkin = "Not A Skin!";
        settings.Validate();
        Assert.Equal(SkinCatalog.DefaultSkin, settings.AppearanceSkin);
    }

    private static AppSettings CreateValidSettings() => new()
    {
        FeedSources = [FeedConfiguration.FromLegacyUrl("https://example.com/feed.xml")],
        OutputDirectory = "audio",
        Retention = "12 hours",
        AppearanceTheme = "light"
    };
}
