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

    public static double EffectiveWidth(double skinWidth, bool maximized) =>
        maximized ? 0 : Math.Clamp(skinWidth, MinWidth, MaxWidth);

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
        var elevated = ColorMath.Parse(palette.ElevatedBackground);
        var highlight = ColorMath.Parse(palette.Highlight);
        var border = ColorMath.Parse(active ? palette.WindowBorderActive : palette.WindowBorder);
        var light = ColorMath.IsLight(window);
        var white = new ColorMath.Rgba(window.A, 255, 255, 255);
        var coolWhite = new ColorMath.Rgba(window.A, 236, 246, 255);
        var black = new ColorMath.Rgba(window.A, 0, 0, 0);

        var specularTarget = light ? white : ColorMath.Mix(coolWhite, highlight, 0.28);
        var specular = ColorMath.Mix(window, specularTarget, 0.16 + (0.42 * strength));
        var face = ColorMath.Mix(window, elevated, 0.28 + (0.30 * strength));
        var shadow = ColorMath.Mix(window, black, 0.14 + (0.34 * strength));
        var well = ColorMath.Mix(border, black, 0.22 + (0.28 * strength));
        var outer = ColorMath.Mix(border, light ? black : white, 0.12 + (0.10 * strength));
        var wellHighlight = ColorMath.Mix(face, specularTarget, 0.22 + (0.18 * strength));

        if (glass)
        {
            var rimOpacity = Math.Clamp((window.A / 255d) + 0.22 + (0.18 * strength), 0.28, 0.78);
            specular = ColorMath.WithOpacity(specular, Math.Min(1, rimOpacity + 0.12));
            face = ColorMath.WithOpacity(face, rimOpacity);
            shadow = ColorMath.WithOpacity(shadow, Math.Min(1, rimOpacity + 0.08));
            well = ColorMath.WithOpacity(well, Math.Min(1, rimOpacity + 0.16));
            outer = ColorMath.WithOpacity(outer, Math.Min(1, rimOpacity + 0.10));
            wellHighlight = ColorMath.WithOpacity(wellHighlight, Math.Min(1, rimOpacity + 0.10));
        }
        else
        {
            specular = specular with { A = 255 };
            face = face with { A = 255 };
            shadow = shadow with { A = 255 };
            well = well with { A = 255 };
            outer = outer with { A = 255 };
            wellHighlight = wellHighlight with { A = 255 };
        }

        return new WindowBevelPalette
        {
            Width = width,
            Strength = strength,
            Enabled = width > 0 && strength > 0,
            Specular = ColorMath.ToHex(specular),
            Face = ColorMath.ToHex(face),
            Shadow = ColorMath.ToHex(shadow),
            Well = ColorMath.ToHex(well),
            WellHighlight = ColorMath.ToHex(wellHighlight),
            Outer = ColorMath.ToHex(outer)
        };
    }
}

public sealed class WindowBevelPalette
{
    public double Width { get; init; }
    public double Strength { get; init; }
    public bool Enabled { get; init; }
    public required string Specular { get; init; }
    public required string Face { get; init; }
    public required string Shadow { get; init; }
    public required string Well { get; init; }
    public required string WellHighlight { get; init; }
    public required string Outer { get; init; }
}
