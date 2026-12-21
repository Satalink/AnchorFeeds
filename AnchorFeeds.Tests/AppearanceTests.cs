using AnchorFeeds.Models;
using AnchorFeeds.Services;
using Xunit;
using YamlDotNet.Serialization;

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
    public void ThemePaletteEditor_EditsEveryTokenWithoutMutatingSource_AndRoundTrips()
    {
        var source = ThemeCatalog.DarkPalette.Clone();
        var editor = new ThemePaletteEditor(source);
        Assert.Equal(ThemeTokens.RequiredTokenNames, editor.Entries.Select(entry => entry.Name));
        for (var index = 0; index < editor.Entries.Count; index++)
        {
            editor.Entries[index].Value = $"#80{index:X6}";
        }

        var settings = CreateValidSettings();
        settings.AppearanceTheme = ThemeCatalog.Custom;
        settings.CustomTheme = editor.CreatePalette();
        Assert.Equal(ThemeCatalog.DarkPalette.Accent, source.Accent);
        var yaml = new SerializerBuilder().Build().Serialize(settings);
        var restored = new DeserializerBuilder().IgnoreUnmatchedProperties().Build().Deserialize<AppSettings>(yaml);
        restored.Validate();
        Assert.Equal(ThemeCatalog.Custom, restored.AppearanceTheme);
        var restoredColors = restored.CustomTheme!.ToDictionary();
        foreach (var entry in editor.Entries)
        {
            Assert.Equal(entry.Value, restoredColors[entry.Name]);
        }
    }

    [Fact]
    public void ThemePaletteEditor_RejectsInvalidColor()
    {
        var editor = new ThemePaletteEditor(ThemeCatalog.LightPalette);
        editor.Entries.Single(entry => entry.Name == nameof(ThemeTokens.Accent)).Value = "#12345";
        Assert.Throws<InvalidDataException>(editor.CreatePalette);
    }

    [Fact]
    public void ThemePicker_CanEnableAndSelectCustomAfterEditing()
    {
        var picker = new ThemePicker(ThemeCatalog.Dark, SkinCatalog.Classic);
        Assert.DoesNotContain(picker.GetChoices(), choice => choice.Id == ThemeCatalog.Custom);
        picker.EnableCustom();
        Assert.Equal(ThemeCatalog.Custom, picker.SelectTheme(ThemeCatalog.Custom));
        Assert.Contains(picker.GetChoices(), choice => choice.Id == ThemeCatalog.Custom);
        picker.SelectSkin(SkinCatalog.BroadcastStudio);
        Assert.Contains(picker.GetChoices(), choice => choice.Id == ThemeCatalog.Custom);

        var reopened = new ThemePicker(ThemeCatalog.Dark, SkinCatalog.Classic, includeCustom: true);
        Assert.Equal(ThemeCatalog.Custom, reopened.SelectTheme(ThemeCatalog.Custom));
    }

    [Fact]
    public void NamedThemes_RoundTripAndSelectWithoutOverwritingLegacyCustom()
    {
        var settings = CreateValidSettings();
        settings.AppearanceTheme = ThemeCatalog.Custom;
        settings.CustomTheme = ThemeCatalog.LightPalette.Clone();
        settings.NamedThemes =
        [
            new NamedTheme { Name = "Night", Palette = ThemeCatalog.DarkPalette.Clone() },
            new NamedTheme { Name = "Studio", Palette = ThemeCatalog.BroadcastStudioPalette.Clone() }
        ];
        settings.SelectedCustomTheme = "night";

        var yaml = new SerializerBuilder().Build().Serialize(settings);
        var restored = new DeserializerBuilder().IgnoreUnmatchedProperties().Build().Deserialize<AppSettings>(yaml);
        restored.Validate();
        Assert.Equal("Night", restored.SelectedCustomTheme);
        Assert.Equal(ThemeCatalog.DarkPalette.Accent, restored.GetActiveCustomTheme()!.Accent);
        Assert.Equal(ThemeCatalog.LightPalette.Accent, restored.CustomTheme!.Accent);
        restored.SelectedCustomTheme = "Studio";
        Assert.Equal(ThemeCatalog.BroadcastStudioPalette.Accent, restored.GetActiveCustomTheme()!.Accent);
        restored.SelectedCustomTheme = null;
        Assert.Equal(ThemeCatalog.LightPalette.Accent, restored.GetActiveCustomTheme()!.Accent);
    }

    [Fact]
    public void NamedThemes_RejectDuplicatesAndMissingSelection()
    {
        var settings = CreateValidSettings();
        settings.NamedThemes =
        [
            new NamedTheme { Name = "Night", Palette = ThemeCatalog.DarkPalette.Clone() },
            new NamedTheme { Name = " night ", Palette = ThemeCatalog.LightPalette.Clone() }
        ];
        Assert.Throws<InvalidDataException>(settings.Validate);

        settings.NamedThemes.RemoveAt(1);
        settings.AppearanceTheme = ThemeCatalog.Custom;
        settings.SelectedCustomTheme = "Missing";
        Assert.Throws<InvalidDataException>(settings.Validate);
    }

    [Fact]
    public void NamedThemes_SelectedPaletteWorksWithoutLegacyCustomTheme()
    {
        var settings = CreateValidSettings();
        settings.AppearanceTheme = ThemeCatalog.Custom;
        settings.NamedThemes = [new NamedTheme { Name = "Night", Palette = ThemeCatalog.DarkPalette.Clone() }];
        settings.SelectedCustomTheme = "Night";
        settings.Validate();

        var resolved = ThemeService.ResolvePalette(settings.AppearanceTheme, settings.GetActiveCustomTheme(), settings.AppearanceSkin);
        Assert.Equal(ThemeCatalog.DarkPalette.Accent, resolved.Accent);
        Assert.Null(settings.CustomTheme);
    }

    [Fact]
    public void NamedThemes_CloneDoesNotChangeOriginal()
    {
        var original = new NamedTheme { Name = "Night", Palette = ThemeCatalog.DarkPalette.Clone() };
        var copy = original.Clone();
        copy.Name = "Night copy";
        copy.Palette.Accent = "#FF123456";
        Assert.Equal("Night", original.Name);
        Assert.Equal(ThemeCatalog.DarkPalette.Accent, original.Palette.Accent);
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
