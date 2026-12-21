using Microsoft.Win32;
using System.Windows;
using System.Windows.Media;
using AnchorFeeds.Models;
using Color = System.Windows.Media.Color;

namespace AnchorFeeds.Services;

public static class ThemeService
{
    private static bool _systemThemeSelected;
    private static ThemeTokens? _customTheme;
    private static string _currentTheme = ThemeCatalog.Light;

    public static string CurrentTheme => _currentTheme;
    public static ThemeTokens CurrentPalette { get; private set; } = ThemeCatalog.LightPalette.Clone();

    static ThemeService()
    {
        SystemParameters.StaticPropertyChanged += (_, _) =>
        {
            if (_systemThemeSelected && Application.Current is { } application)
            {
                application.Dispatcher.InvokeAsync(() => Apply(ThemeCatalog.SystemDesktop, _customTheme));
            }
        };
    }

    public static void ReapplyCurrent() => Apply(_currentTheme, _customTheme, SkinService.CurrentSkin);

    public static void Apply(string theme, ThemeTokens? customTheme = null, string? skin = null)
    {
        _customTheme = customTheme?.Clone();
        var resolvedTheme = ThemePicker.FallbackThemeForSkin(theme, skin ?? SkinService.CurrentSkin);
        _currentTheme = string.IsNullOrWhiteSpace(resolvedTheme) ? ThemeCatalog.Light : resolvedTheme.Trim();
        _systemThemeSelected = _currentTheme.Equals(ThemeCatalog.SystemDesktop, StringComparison.OrdinalIgnoreCase);

        ThemeTokens palette;
        if (_systemThemeSelected)
        {
            palette = ThemeCatalog.Resolve(ThemeCatalog.SystemDesktop, _customTheme, GetSystemDesktopPalette());
        }
        else
        {
            palette = ThemeCatalog.Resolve(_currentTheme, _customTheme);
        }

        ApplyPalette(palette);
    }

    public static ThemeTokens ResolvePalette(string theme, ThemeTokens? customTheme = null, string? skin = null)
    {
        var resolvedTheme = ThemePicker.FallbackThemeForSkin(theme, skin);
        if (resolvedTheme.Equals(ThemeCatalog.SystemDesktop, StringComparison.OrdinalIgnoreCase))
        {
            return ThemeCatalog.Resolve(resolvedTheme, customTheme, GetSystemDesktopPalette());
        }

        return ThemeCatalog.Resolve(resolvedTheme, customTheme);
    }

    private static void ApplyPalette(ThemeTokens palette)
    {
        palette.Validate(_currentTheme);
        CurrentPalette = palette.Clone();
        if (Application.Current is null)
        {
            return;
        }

        var resources = Application.Current.Resources;
        resources["WindowBackgroundBrush"] = Brush(palette.WindowBackground);
        resources["TitleBarBackgroundBrush"] = Brush(palette.TitleBarBackground);
        resources["TitleBarForegroundBrush"] = Brush(palette.TitleBarForeground);
        resources["TitleBarInactiveForegroundBrush"] = Brush(palette.TitleBarInactiveForeground);
        resources["SidebarBackgroundBrush"] = Brush(palette.SidebarBackground);
        resources["SurfaceBackgroundBrush"] = Brush(palette.SurfaceBackground);
        resources["ReadArticleBackgroundBrush"] = DarkenBrush(
            palette.SurfaceBackground,
            ColorMath.IsLight(ColorMath.Parse(palette.SurfaceBackground)) ? 0.93 : 0.78);
        resources["ElevatedBackgroundBrush"] = Brush(palette.ElevatedBackground);
        resources["TextPrimaryBrush"] = Brush(palette.TextPrimary);
        resources["TextSecondaryBrush"] = Brush(palette.TextSecondary);
        resources["TextMutedBrush"] = Brush(palette.TextMuted);
        resources["BorderBrush"] = Brush(palette.Border);
        resources["WindowBorderBrush"] = Brush(palette.WindowBorder);
        resources["WindowBorderActiveBrush"] = Brush(palette.WindowBorderActive);
        resources["AccentBrush"] = Brush(palette.Accent);
        resources["AccentHoverBrush"] = Brush(palette.AccentHover);
        resources["AccentPressedBrush"] = Brush(palette.AccentPressed);
        resources["AccentTextBrush"] = Brush(palette.AccentText);
        resources["HighlightBrush"] = Brush(palette.Highlight);
        resources["LiveIndicatorBrush"] = Brush(palette.LiveIndicator);
        resources["DangerBrush"] = Brush(palette.Danger);
        resources["CloseButtonHoverBrush"] = Brush(palette.CloseButtonHover);
        resources["CloseButtonHoverForegroundBrush"] = Brush(palette.CloseButtonHoverForeground);
        resources["CaptionButtonHoverBrush"] = Brush(palette.CaptionButtonHover);
        resources["ImageBackgroundBrush"] = Brush(palette.ImageBackground);
        resources["ArticleTextBackgroundBrush"] = Brush(palette.ArticleTextBackground);
        resources["ArticleTextForegroundBrush"] = Brush(palette.ArticleTextForeground);
        resources["SelectedBackgroundBrush"] = Brush(palette.SelectedBackground);
        resources["MenuHoverBackgroundBrush"] = Brush(palette.MenuHoverBackground);
        resources["MenuHoverTextBrush"] = Brush(palette.MenuHoverText);
        resources[SystemColors.HighlightBrushKey] = Brush(palette.MenuHoverBackground);
        resources[SystemColors.HighlightTextBrushKey] = Brush(palette.MenuHoverText);
    }

    private static ThemeTokens GetSystemDesktopPalette()
    {
        if (SystemParameters.HighContrast)
        {
            return ThemeCatalog.Create(
                ColorString(SystemColors.WindowColor),
                ColorString(SystemColors.WindowColor),
                ColorString(SystemColors.ControlColor),
                ColorString(SystemColors.WindowTextColor),
                ColorString(SystemColors.GrayTextColor),
                ColorString(SystemColors.WindowFrameColor),
                ColorString(SystemColors.HighlightColor),
                ColorString(SystemColors.HighlightTextColor),
                ColorString(SystemColors.ControlColor),
                ColorString(SystemColors.WindowColor),
                ColorString(SystemColors.WindowTextColor),
                ColorString(SystemColors.HighlightColor),
                ColorString(SystemColors.HighlightColor),
                ColorString(SystemColors.HighlightTextColor),
                "#22000000",
                ColorString(SystemColors.WindowFrameColor),
                ColorString(SystemColors.HighlightColor));
        }

        var appsUseLightTheme = Registry.GetValue(
            @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            "AppsUseLightTheme",
            null) is not int lightTheme || lightTheme != 0;
        var accent = ColorString(SystemColors.HighlightColor);
        var accentText = ColorString(SystemColors.HighlightTextColor);

        return appsUseLightTheme
            ? ThemeCatalog.Create(
                "#FFF3F3F3",
                ColorString(SystemColors.WindowColor),
                ColorString(SystemColors.ControlColor),
                ColorString(SystemColors.WindowTextColor),
                ColorString(SystemColors.GrayTextColor),
                ColorString(SystemColors.WindowFrameColor),
                accent,
                accentText,
                ColorString(SystemColors.ControlColor),
                ColorString(SystemColors.WindowColor),
                ColorString(SystemColors.WindowTextColor),
                accent,
                accent,
                accentText,
                "#14000000",
                ColorString(SystemColors.WindowFrameColor),
                "#FFD13438")
            : ThemeCatalog.Create(
                "#FF202020",
                "#FF202020",
                "#FF2D2D2D",
                "#FFF1F1F1",
                "#FFC5C5C5",
                "#FF454545",
                accent,
                accentText,
                "#FF2D2D2D",
                "#FF202020",
                "#FFF1F1F1",
                accent,
                accent,
                accentText,
                "#22FFFFFF",
                "#FF454545",
                "#FFFF6B6B");
    }

    private static string ColorString(Color color) => color.ToString();

    private static SolidColorBrush DarkenBrush(string color, double factor)
    {
        var source = (Color)ColorConverter.ConvertFromString(color);
        var darkened = Color.FromArgb(
            source.A,
            (byte)Math.Round(source.R * factor),
            (byte)Math.Round(source.G * factor),
            (byte)Math.Round(source.B * factor));
        var brush = new SolidColorBrush(darkened);
        brush.Freeze();
        return brush;
    }

    private static SolidColorBrush Brush(string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }
}
