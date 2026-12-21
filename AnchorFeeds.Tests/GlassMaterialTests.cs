using AnchorFeeds.Models;
using AnchorFeeds.Services;
using Xunit;

namespace AnchorFeeds.Tests;

public sealed class GlassMaterialTests
{
    [Fact]
    public void GlassMaterial_FrostsThemeColorsWithoutChangingHue()
    {
        var glass = GlassMaterial.Apply(
            ThemeCatalog.LightPalette,
            SkinCatalog.ModernGlassSkin.Tokens,
            "acrylic");

        AssertHuePreserved(ThemeCatalog.LightPalette.WindowBackground, glass.WindowBackground);
        AssertHuePreserved(ThemeCatalog.LightPalette.SurfaceBackground, glass.SurfaceBackground);
        AssertHuePreserved(ThemeCatalog.LightPalette.ElevatedBackground, glass.ElevatedBackground);
        Assert.True(ColorMath.Parse(glass.WindowBackground).A < 80);
        Assert.InRange(ColorMath.Parse(glass.SurfaceBackground).A, 100, 150);
        Assert.InRange(ColorMath.Parse(glass.ElevatedBackground).A, 140, 190);
        Assert.InRange(ColorMath.Parse(glass.SelectedBackground).A, 180, 220);
        Assert.Equal(ThemeCatalog.LightPalette.TextPrimary, glass.TextPrimary);
        Assert.Equal(ThemeCatalog.LightPalette.Accent, glass.Accent);
    }

    [Theory]
    [InlineData("dark")]
    [InlineData("charcoal")]
    [InlineData("modern-glass")]
    public void GlassMaterial_UsesActiveThemePalette(string themeId)
    {
        var theme = themeId == SkinCatalog.ModernGlass
            ? ThemeCatalog.ModernGlassPalette
            : ThemeCatalog.GetBuiltInPalette(themeId);
        var glass = GlassMaterial.Apply(theme, SkinCatalog.ModernGlassSkin.Tokens, "acrylic");

        AssertHuePreserved(theme.WindowBackground, glass.WindowBackground);
        AssertHuePreserved(theme.Accent, glass.Accent);
        Assert.NotEqual(theme.WindowBackground, glass.WindowBackground);
    }

    [Theory]
    [InlineData(SkinCatalog.Classic)]
    [InlineData(SkinCatalog.BroadcastStudio)]
    [InlineData(SkinCatalog.EditorialDesk)]
    public void GlassMaterial_LeavesOpaqueSkinsUnchanged(string skinId)
    {
        var skin = SkinCatalog.Resolve(skinId);
        var theme = skin.DefaultTheme ?? ThemeCatalog.DarkPalette;
        var result = GlassMaterial.Apply(theme, skin.Tokens, "none");

        Assert.Equal(theme.WindowBackground, result.WindowBackground);
        Assert.Equal(theme.SurfaceBackground, result.SurfaceBackground);
        Assert.Equal(theme.ElevatedBackground, result.ElevatedBackground);
        Assert.Equal(255, ColorMath.Parse(result.WindowBackground).A);
    }

    [Fact]
    public void GlassMaterial_RaisesOpacityWhenSystemBackdropIsUnavailable()
    {
        var acrylic = GlassMaterial.Apply(ThemeCatalog.DarkPalette, SkinCatalog.ModernGlassSkin.Tokens, "acrylic");
        var fallback = GlassMaterial.Apply(ThemeCatalog.DarkPalette, SkinCatalog.ModernGlassSkin.Tokens, "translucent");

        Assert.True(ColorMath.Parse(fallback.WindowBackground).A > ColorMath.Parse(acrylic.WindowBackground).A);
        Assert.True(ColorMath.Parse(fallback.SurfaceBackground).A > ColorMath.Parse(acrylic.SurfaceBackground).A);
    }

    [Fact]
    public void UserSkin_LoadsOptionalGlassOpacityTokens()
    {
        var directory = Path.Combine(Path.GetTempPath(), "AnchorFeedsGlassSkins", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            File.WriteAllText(Path.Combine(directory, "frost.yaml"), """
                id: frost
                display_name: Frost
                tokens:
                  backdrop_mode: acrylic
                  window_tint_opacity: 0.22
                  pane_opacity: 0.5
                  card_opacity: 0.66
                  selected_opacity: 0.8
                """);

            var discovered = UserSkinService.Discover([directory]);
            var frost = Assert.Single(discovered.Skins);
            Assert.Equal(0.22, frost.Tokens.WindowTintOpacity);
            Assert.Equal(0.5, frost.Tokens.PaneOpacity);
            Assert.Equal(0.66, frost.Tokens.CardOpacity);
            Assert.Equal(0.8, frost.Tokens.SelectedOpacity);
            Assert.True(frost.Tokens.UsesGlassMaterial);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static void AssertHuePreserved(string original, string glass)
    {
        var source = ColorMath.Parse(original);
        var frosted = ColorMath.Parse(glass);
        Assert.Equal(source.R, frosted.R);
        Assert.Equal(source.G, frosted.G);
        Assert.Equal(source.B, frosted.B);
    }
}
