using AnchorFeeds.Models;

namespace AnchorFeeds.Services;

/// <summary>
/// Composes a skin's structural tokens with a theme palette.
/// Skins never supply colors; contrast sidebar treatments are derived from the active theme.
/// </summary>
public static class SkinComposition
{
    public const double MinimumBodyContrast = 4.5;
    public const double MinimumSidebarContrast = 4.5;

    public static SkinCompositionResult Compose(ThemeTokens theme, SkinTokens skin)
    {
        theme.Validate("theme");
        skin.Validate("skin");

        var sidebarStyle = skin.SidebarStyle.Trim().ToLowerInvariant();
        var playerBarStyle = skin.PlayerBarStyle.Trim().ToLowerInvariant();
        var useAccentPrimary = sidebarStyle is "contrast" or "floating" ||
                               playerBarStyle is "broadcast" or "glass" or "editorial";
        var sidebarBackground = sidebarStyle switch
        {
            "floating" => theme.SidebarBackground,
            "contrast" => ContrastSidebar(theme).Background,
            _ => theme.SidebarBackground
        };

        string sidebarForeground;
        string sidebarMuted;
        string sidebarBorder;
        string sidebarHover;
        string navBackground;
        string navForeground;
        string primaryBackground;
        string primaryForeground;

        if (sidebarStyle == "contrast")
        {
            var contrast = ContrastSidebar(theme);
            sidebarBackground = contrast.Background;
            sidebarForeground = contrast.Foreground;
            sidebarMuted = contrast.Muted;
            sidebarBorder = contrast.Border;
            sidebarHover = contrast.Hover;
            navBackground = "#00000000";
            navForeground = sidebarForeground;
            primaryBackground = theme.Accent;
            primaryForeground = theme.AccentText;
        }
        else
        {
            var sidebarColor = ColorMath.Parse(sidebarBackground);
            var preferredForeground = ColorMath.Parse(theme.TextPrimary);
            sidebarForeground = ColorMath.ContrastRatio(preferredForeground, sidebarColor) >= MinimumSidebarContrast
                ? theme.TextPrimary
                : ColorMath.ToHex(ColorMath.EnsureContrast(
                    ColorMath.IsLight(sidebarColor)
                        ? new ColorMath.Rgba(255, 16, 18, 22)
                        : new ColorMath.Rgba(255, 248, 249, 250),
                    sidebarColor,
                    MinimumSidebarContrast));
            sidebarMuted = ColorMath.ToHex(ColorMath.EnsureContrast(
                ColorMath.ContrastRatio(ColorMath.Parse(theme.TextSecondary), sidebarColor) >= 3.0
                    ? ColorMath.Parse(theme.TextSecondary)
                    : ColorMath.Mix(ColorMath.Parse(sidebarForeground), sidebarColor, 0.32),
                sidebarColor,
                3.0));
            sidebarBorder = theme.Border;
            sidebarHover = theme.Highlight;
            navBackground = sidebarStyle == "floating" ? "#00000000" : theme.ElevatedBackground;
            navForeground = sidebarForeground;
            primaryBackground = useAccentPrimary ? theme.Accent : theme.ElevatedBackground;
            primaryForeground = useAccentPrimary ? theme.AccentText : theme.TextPrimary;
        }

        var result = new SkinCompositionResult
        {
            SidebarStyle = sidebarStyle,
            SidebarBackground = sidebarBackground,
            SidebarForeground = sidebarForeground,
            SidebarMuted = sidebarMuted,
            SidebarBorder = sidebarBorder,
            SidebarHover = sidebarHover,
            NavButtonBackground = navBackground,
            NavButtonForeground = navForeground,
            PrimaryActionBackground = primaryBackground,
            PrimaryActionForeground = primaryForeground,
            BodyContrast = ColorMath.ContrastRatio(
                ColorMath.Parse(theme.TextPrimary),
                ColorMath.Parse(theme.SurfaceBackground)),
            TitleContrast = ColorMath.ContrastRatio(
                ColorMath.Parse(theme.TitleBarForeground),
                ColorMath.Parse(theme.TitleBarBackground)),
            SidebarContrast = ColorMath.ContrastRatio(
                ColorMath.Parse(sidebarForeground),
                ColorMath.Parse(sidebarBackground))
        };

        result.ValidateLegibility();
        return result;
    }

    private static ContrastSidebarColors ContrastSidebar(ThemeTokens theme)
    {
        var window = ColorMath.Parse(theme.WindowBackground);
        var surface = ColorMath.Parse(theme.SurfaceBackground);
        var sidebar = ColorMath.Parse(theme.SidebarBackground);
        var text = ColorMath.Parse(theme.TextPrimary);
        var accent = ColorMath.Parse(theme.Accent);
        var black = new ColorMath.Rgba(255, 0, 0, 0);
        var white = new ColorMath.Rgba(255, 248, 249, 250);

        ColorMath.Rgba background;
        var paletteSidebarDiffers = ColorMath.ContrastRatio(sidebar, surface) >= 3.0 ||
                                    ColorMath.ContrastRatio(sidebar, window) >= 3.0;
        if (paletteSidebarDiffers)
        {
            background = sidebar;
        }
        else if (ColorMath.IsLight(window))
        {
            background = ColorMath.Mix(ColorMath.Mix(text, accent, 0.16), black, 0.18);
        }
        else
        {
            background = ColorMath.Mix(ColorMath.Mix(window, black, 0.46), accent, 0.08);
        }

        var foreground = ColorMath.IsLight(background)
            ? ColorMath.EnsureContrast(text, background, MinimumSidebarContrast)
            : ColorMath.EnsureContrast(white, background, 7);
        var muted = ColorMath.EnsureContrast(ColorMath.Mix(foreground, background, 0.32), background, 3.0);
        var border = ColorMath.Mix(background, accent, 0.42);
        var hover = ColorMath.Mix(background, foreground, 0.14);
        return new ContrastSidebarColors(
            ColorMath.ToHex(background),
            ColorMath.ToHex(foreground),
            ColorMath.ToHex(muted),
            ColorMath.ToHex(border),
            ColorMath.ToHex(hover));
    }

    private readonly record struct ContrastSidebarColors(
        string Background,
        string Foreground,
        string Muted,
        string Border,
        string Hover);
}

public sealed class SkinCompositionResult
{
    public required string SidebarStyle { get; init; }
    public required string SidebarBackground { get; init; }
    public required string SidebarForeground { get; init; }
    public required string SidebarMuted { get; init; }
    public required string SidebarBorder { get; init; }
    public required string SidebarHover { get; init; }
    public required string NavButtonBackground { get; init; }
    public required string NavButtonForeground { get; init; }
    public required string PrimaryActionBackground { get; init; }
    public required string PrimaryActionForeground { get; init; }
    public double BodyContrast { get; init; }
    public double TitleContrast { get; init; }
    public double SidebarContrast { get; init; }

    public void ValidateLegibility()
    {
        if (BodyContrast < SkinComposition.MinimumBodyContrast)
        {
            throw new InvalidDataException(
                $"Theme body contrast {BodyContrast:0.00} is below {SkinComposition.MinimumBodyContrast}.");
        }

        if (TitleContrast < 3.0)
        {
            throw new InvalidDataException($"Theme title-bar contrast {TitleContrast:0.00} is too low.");
        }

        if (SidebarContrast < SkinComposition.MinimumSidebarContrast)
        {
            throw new InvalidDataException(
                $"Sidebar contrast {SidebarContrast:0.00} is below {SkinComposition.MinimumSidebarContrast}.");
        }

        var mutedContrast = ColorMath.ContrastRatio(
            ColorMath.Parse(SidebarMuted),
            ColorMath.Parse(SidebarBackground));
        if (mutedContrast < 3.0)
        {
            throw new InvalidDataException($"Sidebar muted contrast {mutedContrast:0.00} is too low.");
        }

        var actionContrast = ColorMath.ContrastRatio(
            ColorMath.Parse(PrimaryActionForeground),
            ColorMath.Parse(PrimaryActionBackground));
        if (actionContrast < 3.0)
        {
            throw new InvalidDataException($"Primary action contrast {actionContrast:0.00} is too low.");
        }
    }
}
