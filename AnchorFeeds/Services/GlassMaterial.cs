using System.Windows;
using System.Windows.Media;
using AnchorFeeds.Models;
using Color = System.Windows.Media.Color;

namespace AnchorFeeds.Services;

/// <summary>
/// Applies skin-owned glass/translucency to the active theme colors.
/// Themes keep the hues; glass skins only change alpha and specular borders.
/// </summary>
public static class GlassMaterial
{
    public const double DefaultWindowTint = 0.18;
    public const double DefaultPane = 0.48;
    public const double DefaultCard = 0.62;
    public const double DefaultSelected = 0.78;
    public const double FallbackWindowTint = 0.82;
    public const double FallbackPane = 0.88;
    public const double FallbackCard = 0.92;
    public const double FallbackSelected = 0.94;

    public static bool UsesGlass(SkinTokens tokens) =>
        tokens.BackdropCapability.Equals("acrylic", StringComparison.OrdinalIgnoreCase) ||
        tokens.BackdropCapability.Equals("mica", StringComparison.OrdinalIgnoreCase);

    public static double WindowTint(SkinTokens tokens, bool systemBackdrop)
    {
        if (!UsesGlass(tokens))
        {
            return 1;
        }

        var requested = tokens.WindowTintOpacity < 0.999 ? tokens.WindowTintOpacity : DefaultWindowTint;
        return systemBackdrop ? requested : Math.Max(requested, FallbackWindowTint);
    }

    public static double Pane(SkinTokens tokens, bool systemBackdrop)
    {
        if (!UsesGlass(tokens))
        {
            return 1;
        }

        var requested = tokens.PaneOpacity < 0.999 ? tokens.PaneOpacity : DefaultPane;
        return systemBackdrop ? requested : Math.Max(requested, FallbackPane);
    }

    public static double Card(SkinTokens tokens, bool systemBackdrop)
    {
        if (!UsesGlass(tokens))
        {
            return 1;
        }

        var requested = tokens.CardOpacity < 0.999 ? tokens.CardOpacity : DefaultCard;
        return systemBackdrop ? requested : Math.Max(requested, FallbackCard);
    }

    public static double Selected(SkinTokens tokens, bool systemBackdrop)
    {
        if (!UsesGlass(tokens))
        {
            return 1;
        }

        var requested = tokens.SelectedOpacity < 0.999 ? tokens.SelectedOpacity : DefaultSelected;
        return systemBackdrop ? requested : Math.Max(requested, FallbackSelected);
    }

    public static string SpecularBorder(string themeBorder, string themeWindow)
    {
        var border = ColorMath.Parse(themeBorder);
        var highlight = ColorMath.IsLight(ColorMath.Parse(themeWindow))
            ? new ColorMath.Rgba(170, 255, 255, 255)
            : new ColorMath.Rgba(160, 236, 246, 255);
        var mixed = ColorMath.Mix(border, highlight, 0.58);
        return ColorMath.ToHex(mixed);
    }

    public static ThemeTokens Apply(ThemeTokens theme, SkinTokens tokens, string effectiveBackdrop)
    {
        var glass = theme.Clone();
        if (!UsesGlass(tokens))
        {
            return glass;
        }

        var systemBackdrop = WindowBackdropPolicy.UsesSystemBackdrop(effectiveBackdrop);
        var window = WindowTint(tokens, systemBackdrop);
        var pane = Pane(tokens, systemBackdrop);
        var card = Card(tokens, systemBackdrop);
        var selected = Selected(tokens, systemBackdrop);
        var specular = SpecularBorder(theme.Border, theme.WindowBackground);

        glass.WindowBackground = ColorMath.WithOpacity(theme.WindowBackground, window);
        glass.TitleBarBackground = ColorMath.WithOpacity(theme.TitleBarBackground, window);
        glass.SidebarBackground = ColorMath.WithOpacity(theme.SidebarBackground, pane);
        glass.SurfaceBackground = ColorMath.WithOpacity(theme.SurfaceBackground, pane);
        glass.ElevatedBackground = ColorMath.WithOpacity(theme.ElevatedBackground, card);
        glass.ImageBackground = ColorMath.WithOpacity(theme.ImageBackground, pane);
        glass.ArticleTextBackground = ColorMath.WithOpacity(theme.ArticleTextBackground, card);
        glass.SelectedBackground = ColorMath.WithOpacity(theme.SelectedBackground, selected);
        glass.Highlight = ColorMath.WithOpacity(theme.Highlight, selected);
        glass.Border = specular;
        glass.WindowBorder = ColorMath.WithOpacity(specular, Math.Max(window, 0.45));
        glass.CaptionButtonHover = ColorMath.WithOpacity(theme.CaptionButtonHover, Math.Max(ColorMath.Parse(theme.CaptionButtonHover).A / 255d, 0.22));
        return glass;
    }

    public static void ApplyToResources(SkinTokens tokens, ThemeTokens theme, string effectiveBackdrop)
    {
        if (Application.Current is null)
        {
            return;
        }

        var resources = Application.Current.Resources;
        if (!UsesGlass(tokens))
        {
            resources["GlassBorderBrush"] = resources["BorderBrush"];
            return;
        }

        var glass = Apply(theme, tokens, effectiveBackdrop);
        var systemBackdrop = WindowBackdropPolicy.UsesSystemBackdrop(effectiveBackdrop);
        var pane = Pane(tokens, systemBackdrop);
        var selected = Selected(tokens, systemBackdrop);

        resources["WindowBackgroundBrush"] = Brush(glass.WindowBackground);
        resources["TitleBarBackgroundBrush"] = Brush(glass.TitleBarBackground);
        resources["SurfaceBackgroundBrush"] = Brush(glass.SurfaceBackground);
        resources["ReadArticleBackgroundBrush"] = Brush(ColorMath.WithOpacity(
            Darken(theme.SurfaceBackground, ColorMath.IsLight(ColorMath.Parse(theme.SurfaceBackground)) ? 0.93 : 0.78),
            Pane(tokens, systemBackdrop)));
        resources["ElevatedBackgroundBrush"] = Brush(glass.ElevatedBackground);
        resources["BorderBrush"] = Brush(glass.Border);
        resources["GlassBorderBrush"] = Brush(glass.Border);
        resources["WindowBorderBrush"] = Brush(glass.WindowBorder);
        resources["HighlightBrush"] = Brush(glass.Highlight);
        resources["CaptionButtonHoverBrush"] = Brush(glass.CaptionButtonHover);
        resources["ImageBackgroundBrush"] = Brush(glass.ImageBackground);
        resources["ArticleTextBackgroundBrush"] = Brush(glass.ArticleTextBackground);
        resources["SelectedBackgroundBrush"] = Brush(glass.SelectedBackground);

        resources["SidebarBackgroundBrush"] = Brush(WithExistingRgb("SidebarBackgroundBrush", theme.SidebarBackground, pane));
        resources["SidebarBorderBrush"] = Brush(glass.Border);
        resources["SidebarHoverBrush"] = Brush(WithExistingRgb("SidebarHoverBrush", theme.Highlight, selected));
        if (resources["NavButtonBackgroundBrush"] is SolidColorBrush nav && nav.Color.A > 0)
        {
            resources["NavButtonBackgroundBrush"] = Brush(ColorMath.WithOpacity(ToHex(nav.Color), Card(tokens, systemBackdrop)));
        }
    }

    private static string WithExistingRgb(string resourceKey, string fallback, double opacity)
    {
        if (Application.Current?.Resources[resourceKey] is SolidColorBrush brush)
        {
            return ColorMath.WithOpacity(ToHex(brush.Color), opacity);
        }

        return ColorMath.WithOpacity(fallback, opacity);
    }

    private static string Darken(string color, double factor)
    {
        var source = ColorMath.Parse(color);
        return ColorMath.ToHex(new ColorMath.Rgba(
            source.A,
            (byte)Math.Round(source.R * factor),
            (byte)Math.Round(source.G * factor),
            (byte)Math.Round(source.B * factor)));
    }

    private static string ToHex(Color color) =>
        $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";

    private static SolidColorBrush Brush(string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }
}
