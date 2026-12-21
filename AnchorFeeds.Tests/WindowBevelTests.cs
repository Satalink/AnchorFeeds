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

        Assert.InRange(SkinCatalog.BroadcastStudioSkin.Tokens.WindowBevelWidth, 24, 26);
        Assert.Equal(25, SkinCatalog.BroadcastStudioSkin.Tokens.WindowBevelWidth);
        Assert.InRange(SkinCatalog.BroadcastStudioSkin.Tokens.WindowBevelStrength, 0.8, 1);

        Assert.InRange(SkinCatalog.ModernGlassSkin.Tokens.WindowBevelWidth, 24, 26);
        Assert.Equal(25, SkinCatalog.ModernGlassSkin.Tokens.WindowBevelWidth);
        Assert.InRange(SkinCatalog.ModernGlassSkin.Tokens.WindowBevelStrength, 0.6, 0.85);

        Assert.InRange(SkinCatalog.EditorialDeskSkin.Tokens.WindowBevelWidth, 24, 26);
        Assert.Equal(25, SkinCatalog.EditorialDeskSkin.Tokens.WindowBevelWidth);
        Assert.InRange(SkinCatalog.EditorialDeskSkin.Tokens.WindowBevelStrength, 0.45, 0.7);
    }

    [Fact]
    public void EffectiveWidth_CollapsesWhenMaximized()
    {
        Assert.Equal(25, WindowBevelComposition.EffectiveWidth(25, maximized: false));
        Assert.Equal(0, WindowBevelComposition.EffectiveWidth(25, maximized: true));
        Assert.Equal(0, WindowBevelComposition.EffectiveWidth(0, maximized: false));
    }

    [Fact]
    public void DialogWidth_ScalesBeveledSkinsAndKeepsClassicCollapsed()
    {
        Assert.Equal(0, WindowBevelComposition.DialogWidth(0));
        Assert.Equal(10, WindowBevelComposition.DialogWidth(25));
        Assert.Equal(6, WindowBevelComposition.DialogWidth(10));
        Assert.Equal(4, WindowBevelComposition.DialogWidth(4));
        Assert.Equal(12, WindowBevelComposition.DialogWidth(30));
        Assert.True(WindowBevelComposition.DialogWidth(25) < 25);
    }

    [Theory]
    [InlineData(SkinCatalog.BroadcastStudio)]
    [InlineData(SkinCatalog.ModernGlass)]
    [InlineData(SkinCatalog.EditorialDesk)]
    public void Derive_BuildsOuterDarkToInnerLightPaletteFromEveryTheme(string skinId)
    {
        var skin = SkinCatalog.Resolve(skinId);
        foreach (var theme in ThemePalettes())
        {
            var palette = WindowBevelComposition.Derive(theme, skin.Tokens, active: true, "none");
            Assert.True(palette.Enabled);
            Assert.Equal(skin.Tokens.WindowBevelWidth, palette.Width);
            Assert.True(ThemeTokens.IsHexColor(palette.OuterEdge));
            Assert.True(ThemeTokens.IsHexColor(palette.InnerEdge));
            Assert.True(ThemeTokens.IsHexColor(palette.Well));
            Assert.True(ThemeTokens.IsHexColor(palette.WellHighlight));
            Assert.True(ThemeTokens.IsHexColor(palette.Outer));
            Assert.True(
                ColorMath.RelativeLuminance(ColorMath.Parse(palette.InnerEdge)) >
                ColorMath.RelativeLuminance(ColorMath.Parse(palette.OuterEdge)));
        }
    }

    [Fact]
    public void CreateMiteredFrame_BuildsFourPerpendicularSidesWithFortyFiveDegreeCorners()
    {
        const double width = 400;
        const double height = 240;
        const double bevel = 25;
        var sides = WindowBevelComposition.CreateMiteredFrame(width, height, bevel);

        Assert.Equal(4, sides.Count);
        Assert.Equal(
            [WindowBevelSide.Top, WindowBevelSide.Bottom, WindowBevelSide.Left, WindowBevelSide.Right],
            sides.Select(side => side.Side));

        var top = Assert.Single(sides, side => side.Side == WindowBevelSide.Top);
        Assert.Equal(
            [
                new WindowBevelPoint(0, 0),
                new WindowBevelPoint(width, 0),
                new WindowBevelPoint(width - bevel, bevel),
                new WindowBevelPoint(bevel, bevel)
            ],
            top.Corners);
        Assert.Equal(0, top.GradientOuter.Y);
        Assert.Equal(bevel, top.GradientInner.Y);
        Assert.Equal(top.GradientOuter.X, top.GradientInner.X);

        var bottom = Assert.Single(sides, side => side.Side == WindowBevelSide.Bottom);
        Assert.Equal(height, bottom.GradientOuter.Y);
        Assert.Equal(height - bevel, bottom.GradientInner.Y);
        Assert.Equal(bottom.GradientOuter.X, bottom.GradientInner.X);
        Assert.Contains(new WindowBevelPoint(0, height), bottom.Corners);
        Assert.Contains(new WindowBevelPoint(width, height), bottom.Corners);
        Assert.Contains(new WindowBevelPoint(bevel, height - bevel), bottom.Corners);
        Assert.Contains(new WindowBevelPoint(width - bevel, height - bevel), bottom.Corners);

        var left = Assert.Single(sides, side => side.Side == WindowBevelSide.Left);
        Assert.Equal(0, left.GradientOuter.X);
        Assert.Equal(bevel, left.GradientInner.X);
        Assert.Equal(left.GradientOuter.Y, left.GradientInner.Y);
        Assert.Contains(new WindowBevelPoint(0, 0), left.Corners);
        Assert.Contains(new WindowBevelPoint(bevel, bevel), left.Corners);

        var right = Assert.Single(sides, side => side.Side == WindowBevelSide.Right);
        Assert.Equal(width, right.GradientOuter.X);
        Assert.Equal(width - bevel, right.GradientInner.X);
        Assert.Equal(right.GradientOuter.Y, right.GradientInner.Y);
        Assert.Contains(new WindowBevelPoint(width, 0), right.Corners);
        Assert.Contains(new WindowBevelPoint(width - bevel, bevel), right.Corners);

        Assert.Equal(45, MiterAngleDegrees(top.Corners[0], top.Corners[3]), 5);
        Assert.Equal(45, MiterAngleDegrees(top.Corners[1], top.Corners[2]), 5);
        Assert.Equal(45, MiterAngleDegrees(bottom.Corners[3], bottom.Corners[0]), 5);
        Assert.Equal(45, MiterAngleDegrees(bottom.Corners[2], bottom.Corners[1]), 5);
    }

    [Fact]
    public void CreateMiteredFrame_ReturnsNoSidesWhenBevelCollapses()
    {
        Assert.Empty(WindowBevelComposition.CreateMiteredFrame(400, 240, 0));
        Assert.Equal(0, WindowBevelComposition.ClampBevelWidth(400, 240, 0));
        Assert.Equal(20, WindowBevelComposition.ClampBevelWidth(40, 80, 25));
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
        Assert.True(ColorMath.Parse(palette.OuterEdge).A < 220);
        Assert.True(ColorMath.Parse(palette.InnerEdge).A < 255);
        Assert.True(ColorMath.Parse(palette.Well).A > ColorMath.Parse(palette.OuterEdge).A);
        Assert.True(
            ColorMath.RelativeLuminance(ColorMath.Parse(palette.InnerEdge)) >
            ColorMath.RelativeLuminance(ColorMath.Parse(palette.OuterEdge)));
    }

    [Fact]
    public void Derive_OpaqueSkins_KeepSolidBevelColors()
    {
        var palette = WindowBevelComposition.Derive(
            ThemeCatalog.BroadcastStudioPalette,
            SkinCatalog.BroadcastStudioSkin.Tokens);

        Assert.Equal(255, ColorMath.Parse(palette.OuterEdge).A);
        Assert.Equal(255, ColorMath.Parse(palette.InnerEdge).A);
        Assert.True(
            ColorMath.RelativeLuminance(ColorMath.Parse(palette.InnerEdge)) >
            ColorMath.RelativeLuminance(ColorMath.Parse(palette.OuterEdge)));
    }

    [Fact]
    public void Derive_UserSkinBevel_UsesThemeDerivedPerSideColors()
    {
        var tokens = new SkinTokens
        {
            WindowBevelWidth = 25,
            WindowBevelStrength = 0.8
        };
        var palette = WindowBevelComposition.Derive(ThemeCatalog.DarkPalette, tokens);

        Assert.True(palette.Enabled);
        Assert.Equal(25, palette.Width);
        Assert.True(
            ColorMath.RelativeLuminance(ColorMath.Parse(palette.InnerEdge)) >
            ColorMath.RelativeLuminance(ColorMath.Parse(palette.OuterEdge)));
        Assert.Equal(4, WindowBevelComposition.CreateMiteredFrame(1120, 760, palette.Width).Count);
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
                  window_bevel_width: 25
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
            Assert.Equal(25, chassis.Tokens.WindowBevelWidth);
            Assert.Equal(0.8, chassis.Tokens.WindowBevelStrength);
            Assert.Equal(0, plain.Tokens.WindowBevelWidth);
            Assert.Equal(0, plain.Tokens.WindowBevelStrength);

            var derived = WindowBevelComposition.Derive(ThemeCatalog.LightPalette, chassis.Tokens);
            Assert.True(derived.Enabled);
            Assert.Equal(25, derived.Width);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static double MiterAngleDegrees(WindowBevelPoint outer, WindowBevelPoint inner)
    {
        var dx = Math.Abs(inner.X - outer.X);
        var dy = Math.Abs(inner.Y - outer.Y);
        return Math.Atan2(dy, dx) * (180d / Math.PI);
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
