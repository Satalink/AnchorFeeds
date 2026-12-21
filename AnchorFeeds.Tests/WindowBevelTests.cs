using AnchorFeeds.Models;
using AnchorFeeds.Services;
using Xunit;

namespace AnchorFeeds.Tests;

public sealed class WindowBevelTests
{
    [Fact]
    public void IncludedSkins_ExposeExpectedBevelDefaults()
    {
        Assert.Equal(0, SkinCatalog.ClassicSkin.Tokens.WindowBevelWidth);
        Assert.Equal(0, SkinCatalog.ClassicSkin.Tokens.WindowBevelStrength);

        Assert.InRange(SkinCatalog.BroadcastStudioSkin.Tokens.WindowBevelWidth, 22, 24);
        Assert.InRange(SkinCatalog.BroadcastStudioSkin.Tokens.WindowBevelStrength, 0.8, 1);

        Assert.InRange(SkinCatalog.ModernGlassSkin.Tokens.WindowBevelWidth, 22, 24);
        Assert.InRange(SkinCatalog.ModernGlassSkin.Tokens.WindowBevelStrength, 0.6, 0.85);

        Assert.InRange(SkinCatalog.EditorialDeskSkin.Tokens.WindowBevelWidth, 20, 22);
        Assert.InRange(SkinCatalog.EditorialDeskSkin.Tokens.WindowBevelStrength, 0.45, 0.7);
    }

    [Fact]
    public void EffectiveWidth_CollapsesWhenMaximized()
    {
        Assert.Equal(23, WindowBevelComposition.EffectiveWidth(23, maximized: false));
        Assert.Equal(0, WindowBevelComposition.EffectiveWidth(23, maximized: true));
        Assert.Equal(0, WindowBevelComposition.EffectiveWidth(0, maximized: false));
    }

    [Theory]
    [InlineData(SkinCatalog.BroadcastStudio)]
    [InlineData(SkinCatalog.ModernGlass)]
    [InlineData(SkinCatalog.EditorialDesk)]
    public void Derive_BuildsRaisedPaletteFromEveryTheme(string skinId)
    {
        var skin = SkinCatalog.Resolve(skinId);
        foreach (var theme in ThemePalettes())
        {
            var palette = WindowBevelComposition.Derive(theme, skin.Tokens, active: true, "none");
            Assert.True(palette.Enabled);
            Assert.Equal(skin.Tokens.WindowBevelWidth, palette.Width);
            Assert.True(ThemeTokens.IsHexColor(palette.Specular));
            Assert.True(ThemeTokens.IsHexColor(palette.Face));
            Assert.True(ThemeTokens.IsHexColor(palette.Shadow));
            Assert.True(ThemeTokens.IsHexColor(palette.Well));
            Assert.True(ThemeTokens.IsHexColor(palette.WellHighlight));
            Assert.True(ThemeTokens.IsHexColor(palette.Outer));
            Assert.True(
                ColorMath.RelativeLuminance(ColorMath.Parse(palette.Specular)) >
                ColorMath.RelativeLuminance(ColorMath.Parse(palette.Shadow)));
        }
    }

    [Fact]
    public void Derive_ClassicPalette_StaysDisabled()
    {
        var palette = WindowBevelComposition.Derive(
            ThemeCatalog.LightPalette,
            SkinCatalog.ClassicSkin.Tokens);
        Assert.False(palette.Enabled);
        Assert.Equal(0, palette.Width);
        Assert.Equal(0, palette.Strength);
    }

    [Fact]
    public void Derive_ModernGlass_PreservesTranslucentRimOnAcrylic()
    {
        var palette = WindowBevelComposition.Derive(
            ThemeCatalog.ModernGlassPalette,
            SkinCatalog.ModernGlassSkin.Tokens,
            active: true,
            "acrylic");

        Assert.True(palette.Enabled);
        Assert.True(ColorMath.Parse(palette.Face).A < 220);
        Assert.True(ColorMath.Parse(palette.Specular).A < 255);
        Assert.True(ColorMath.Parse(palette.Shadow).A < 255);
        Assert.True(ColorMath.Parse(palette.Well).A > ColorMath.Parse(palette.Face).A);
    }

    [Fact]
    public void Derive_OpaqueSkins_KeepSolidBevelColors()
    {
        var palette = WindowBevelComposition.Derive(
            ThemeCatalog.BroadcastStudioPalette,
            SkinCatalog.BroadcastStudioSkin.Tokens);

        Assert.Equal(255, ColorMath.Parse(palette.Face).A);
        Assert.Equal(255, ColorMath.Parse(palette.Specular).A);
        Assert.Equal(255, ColorMath.Parse(palette.Shadow).A);
    }

    [Fact]
    public void SkinTokens_RejectOutOfRangeBevelValues()
    {
        var tokens = new SkinTokens { WindowBevelWidth = 31 };
        var widthError = Assert.Throws<InvalidDataException>(() => tokens.Validate("test"));
        Assert.Contains("window_bevel_width", widthError.Message, StringComparison.Ordinal);

        tokens = new SkinTokens { WindowBevelStrength = 1.2 };
        var strengthError = Assert.Throws<InvalidDataException>(() => tokens.Validate("test"));
        Assert.Contains("window_bevel_strength", strengthError.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void UserSkin_LoadsBevelTokens_AndInheritsClassicWhenOmitted()
    {
        var directory = Path.Combine(Path.GetTempPath(), "AnchorFeedsBevelSkins", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            File.WriteAllText(Path.Combine(directory, "chassis.yaml"), """
                id: chassis
                display_name: Chassis
                tokens:
                  window_bevel_width: 24
                  window_bevel_strength: 0.8
                """);
            File.WriteAllText(Path.Combine(directory, "plain.yaml"), """
                id: plain
                display_name: Plain
                tokens:
                  card_corner_radius: 6
                """);

            var discovered = UserSkinService.Discover([directory]);
            var chassis = Assert.Single(discovered.Skins, skin => skin.Id == "chassis");
            var plain = Assert.Single(discovered.Skins, skin => skin.Id == "plain");
            Assert.Equal(24, chassis.Tokens.WindowBevelWidth);
            Assert.Equal(0.8, chassis.Tokens.WindowBevelStrength);
            Assert.Equal(0, plain.Tokens.WindowBevelWidth);
            Assert.Equal(0, plain.Tokens.WindowBevelStrength);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static IEnumerable<ThemeTokens> ThemePalettes()
    {
        yield return ThemeCatalog.LightPalette;
        yield return ThemeCatalog.DarkPalette;
        yield return ThemeCatalog.CharcoalPalette;
        yield return ThemeCatalog.BroadcastStudioPalette;
        yield return ThemeCatalog.ModernGlassPalette;
        yield return ThemeCatalog.EditorialDeskPalette;
        yield return ThemeCatalog.Resolve(ThemeCatalog.SystemDesktop, null, ThemeCatalog.LightPalette);
        yield return ThemeCatalog.Resolve(ThemeCatalog.SystemDesktop, null, ThemeCatalog.DarkPalette);
    }
}
