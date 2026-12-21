using AnchorFeeds.Models;

namespace AnchorFeeds.Services;

/// <summary>
/// Derives the raised window-chassis bevel from skin geometry and the active theme palette.
/// Skins own width and strength; colors always come from the Theme, including glass frost.
/// </summary>
public static class WindowBevelComposition
{
    public const double MinWidth = 0;
    public const double MaxWidth = 30;
    public const double MinStrength = 0;
    public const double MaxStrength = 1;

    public const double DialogBevelScale = 0.4;
    public const double DialogBevelMin = 6;
    public const double DialogBevelMax = 12;

    public static double EffectiveWidth(double skinWidth, bool maximized) =>
        maximized ? 0 : Math.Clamp(skinWidth, MinWidth, MaxWidth);

    /// <summary>
    /// Scales a skin bevel for compact dialogs so a 25px chassis stays readable
    /// without dominating a small prompt. Classic (0px) stays collapsed.
    /// </summary>
    public static double DialogWidth(double skinWidth)
    {
        var width = Math.Clamp(skinWidth, MinWidth, MaxWidth);
        if (width <= 0)
        {
            return 0;
        }

        var scaled = Math.Round(width * DialogBevelScale, MidpointRounding.AwayFromZero);
        return Math.Min(width, Math.Clamp(scaled, DialogBevelMin, DialogBevelMax));
    }

    public static double ClampBevelWidth(double frameWidth, double frameHeight, double bevelWidth)
    {
        if (bevelWidth <= 0 || frameWidth <= 0 || frameHeight <= 0)
        {
            return 0;
        }

        return Math.Min(bevelWidth, Math.Min(frameWidth, frameHeight) / 2d);
    }

    /// <summary>
    /// Builds four 45-degree mitered trapezoids whose perpendicular gradients run
    /// from the darker outer edge to the lighter inner lip.
    /// </summary>
    public static IReadOnlyList<WindowBevelSideGeometry> CreateMiteredFrame(
        double frameWidth,
        double frameHeight,
        double bevelWidth)
    {
        var bevel = ClampBevelWidth(frameWidth, frameHeight, bevelWidth);
        if (bevel <= 0)
        {
            return [];
        }

        var innerRight = frameWidth - bevel;
        var innerBottom = frameHeight - bevel;
        var midX = frameWidth / 2d;
        var midY = frameHeight / 2d;

        return
        [
            new WindowBevelSideGeometry
            {
                Side = WindowBevelSide.Top,
                Corners =
                [
                    new WindowBevelPoint(0, 0),
                    new WindowBevelPoint(frameWidth, 0),
                    new WindowBevelPoint(innerRight, bevel),
                    new WindowBevelPoint(bevel, bevel)
                ],
                GradientOuter = new WindowBevelPoint(midX, 0),
                GradientInner = new WindowBevelPoint(midX, bevel)
            },
            new WindowBevelSideGeometry
            {
                Side = WindowBevelSide.Bottom,
                Corners =
                [
                    new WindowBevelPoint(bevel, innerBottom),
                    new WindowBevelPoint(innerRight, innerBottom),
                    new WindowBevelPoint(frameWidth, frameHeight),
                    new WindowBevelPoint(0, frameHeight)
                ],
                GradientOuter = new WindowBevelPoint(midX, frameHeight),
                GradientInner = new WindowBevelPoint(midX, innerBottom)
            },
            new WindowBevelSideGeometry
            {
                Side = WindowBevelSide.Left,
                Corners =
                [
                    new WindowBevelPoint(0, 0),
                    new WindowBevelPoint(bevel, bevel),
                    new WindowBevelPoint(bevel, innerBottom),
                    new WindowBevelPoint(0, frameHeight)
                ],
                GradientOuter = new WindowBevelPoint(0, midY),
                GradientInner = new WindowBevelPoint(bevel, midY)
            },
            new WindowBevelSideGeometry
            {
                Side = WindowBevelSide.Right,
                Corners =
                [
                    new WindowBevelPoint(frameWidth, 0),
                    new WindowBevelPoint(frameWidth, frameHeight),
                    new WindowBevelPoint(innerRight, innerBottom),
                    new WindowBevelPoint(innerRight, bevel)
                ],
                GradientOuter = new WindowBevelPoint(frameWidth, midY),
                GradientInner = new WindowBevelPoint(innerRight, midY)
            }
        ];
    }

    public static WindowBevelPalette Derive(
        ThemeTokens theme,
        SkinTokens skin,
        bool active = true,
        string effectiveBackdrop = "none")
    {
        theme.Validate("theme");
        skin.Validate("skin");

        var palette = skin.UsesGlassMaterial
            ? GlassMaterial.Apply(theme, skin, effectiveBackdrop)
            : theme;
        var glass = skin.UsesGlassMaterial;
        var strength = Math.Clamp(skin.WindowBevelStrength, MinStrength, MaxStrength);
        var width = Math.Clamp(skin.WindowBevelWidth, MinWidth, MaxWidth);
        var window = ColorMath.Parse(palette.WindowBackground);
        var highlight = ColorMath.Parse(palette.Highlight);
        var border = ColorMath.Parse(active ? palette.WindowBorderActive : palette.WindowBorder);
        var light = ColorMath.IsLight(window);
        var white = new ColorMath.Rgba(window.A, 255, 255, 255);
        var coolWhite = new ColorMath.Rgba(window.A, 236, 246, 255);
        var black = new ColorMath.Rgba(window.A, 0, 0, 0);

        var specularTarget = light ? white : ColorMath.Mix(coolWhite, highlight, 0.28);
        var outerEdge = ColorMath.Mix(window, black, 0.22 + (0.40 * strength));
        var innerEdge = ColorMath.Mix(window, specularTarget, 0.18 + (0.42 * strength));
        var well = ColorMath.Mix(border, black, 0.22 + (0.28 * strength));
        var outer = ColorMath.Mix(border, light ? black : white, 0.12 + (0.10 * strength));
        var wellHighlight = ColorMath.Mix(innerEdge, specularTarget, 0.28 + (0.22 * strength));

        if (ColorMath.RelativeLuminance(innerEdge) <= ColorMath.RelativeLuminance(outerEdge))
        {
            innerEdge = ColorMath.Mix(innerEdge, specularTarget, 0.55);
            outerEdge = ColorMath.Mix(outerEdge, black, 0.35);
        }

        if (glass)
        {
            var rimOpacity = Math.Clamp((window.A / 255d) + 0.22 + (0.18 * strength), 0.28, 0.78);
            outerEdge = ColorMath.WithOpacity(outerEdge, Math.Min(1, rimOpacity + 0.08));
            innerEdge = ColorMath.WithOpacity(innerEdge, Math.Min(1, rimOpacity + 0.12));
            well = ColorMath.WithOpacity(well, Math.Min(1, rimOpacity + 0.16));
            outer = ColorMath.WithOpacity(outer, Math.Min(1, rimOpacity + 0.10));
            wellHighlight = ColorMath.WithOpacity(wellHighlight, Math.Min(1, rimOpacity + 0.10));
        }
        else
        {
            outerEdge = outerEdge with { A = 255 };
            innerEdge = innerEdge with { A = 255 };
            well = well with { A = 255 };
            outer = outer with { A = 255 };
            wellHighlight = wellHighlight with { A = 255 };
        }

        return new WindowBevelPalette
        {
            Width = width,
            Strength = strength,
            Enabled = width > 0 && strength > 0,
            OuterEdge = ColorMath.ToHex(outerEdge),
            InnerEdge = ColorMath.ToHex(innerEdge),
            Well = ColorMath.ToHex(well),
            WellHighlight = ColorMath.ToHex(wellHighlight),
            Outer = ColorMath.ToHex(outer)
        };
    }
}

public enum WindowBevelSide
{
    Top,
    Bottom,
    Left,
    Right
}

public readonly record struct WindowBevelPoint(double X, double Y);

public sealed class WindowBevelSideGeometry
{
    public required WindowBevelSide Side { get; init; }
    public required IReadOnlyList<WindowBevelPoint> Corners { get; init; }
    public required WindowBevelPoint GradientOuter { get; init; }
    public required WindowBevelPoint GradientInner { get; init; }
}

public sealed class WindowBevelPalette
{
    public double Width { get; init; }
    public double Strength { get; init; }
    public bool Enabled { get; init; }
    public required string OuterEdge { get; init; }
    public required string InnerEdge { get; init; }
    public required string Well { get; init; }
    public required string WellHighlight { get; init; }
    public required string Outer { get; init; }
}
