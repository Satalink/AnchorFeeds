namespace AnchorFeeds.Models;

public static class ThemeCatalog
{
    public const string Light = "light";
    public const string Dark = "dark";
    public const string Charcoal = "charcoal";
    public const string SystemDesktop = "system_desktop";
    public const string Custom = "custom";

    public static IReadOnlyList<string> BuiltInThemeIds { get; } =
        [Light, Dark, Charcoal, SystemDesktop];

    public static IReadOnlyList<string> SupportedThemeIds { get; } =
        [Light, Dark, Charcoal, SystemDesktop, Custom];

    public static ThemeTokens LightPalette { get; } = Create(
        windowBackground: "#FFF4F6F8",
        surfaceBackground: "#FFFFFFFF",
        elevatedBackground: "#FFF8F9FA",
        textPrimary: "#FF20252B",
        textSecondary: "#FF606B78",
        border: "#FFE2E5E9",
        accent: "#FF2563A6",
        accentText: "#FFFFFFFF",
        imageBackground: "#FFF3F5F7",
        articleTextBackground: "#FFF8F9FA",
        articleTextForeground: "#FF38424D",
        selectedBackground: "#FFD5E5F5",
        menuHoverBackground: "#FF2563A6",
        menuHoverText: "#FFFFFFFF",
        captionButtonHover: "#14000000",
        windowBorder: "#FFD0D5DB",
        liveIndicator: "#FFD13438");

    public static ThemeTokens DarkPalette { get; } = Create(
        windowBackground: "#FF17191D",
        surfaceBackground: "#FF22252A",
        elevatedBackground: "#FF2A2E34",
        textPrimary: "#FFF1F3F5",
        textSecondary: "#FFB0B8C2",
        border: "#FF414750",
        accent: "#FF4C8DCE",
        accentText: "#FFFFFFFF",
        imageBackground: "#FF2A2E34",
        articleTextBackground: "#FF25292F",
        articleTextForeground: "#FFE2E6EB",
        selectedBackground: "#FF31485E",
        menuHoverBackground: "#FF5B96D1",
        menuHoverText: "#FFFFFFFF",
        captionButtonHover: "#22FFFFFF",
        windowBorder: "#FF3A4048",
        liveIndicator: "#FFFF6B6B");

    public static ThemeTokens CharcoalPalette { get; } = Create(
        windowBackground: "#FF202124",
        surfaceBackground: "#FF292B2F",
        elevatedBackground: "#FF33363B",
        textPrimary: "#FFE8EAED",
        textSecondary: "#FFB8BCC2",
        border: "#FF4A4D52",
        accent: "#FF8AB4F8",
        accentText: "#FF202124",
        imageBackground: "#FF33363B",
        articleTextBackground: "#FF2E3035",
        articleTextForeground: "#FFE1E3E6",
        selectedBackground: "#FF3B4655",
        menuHoverBackground: "#FF8AB4F8",
        menuHoverText: "#FF202124",
        captionButtonHover: "#22FFFFFF",
        windowBorder: "#FF3C4043",
        liveIndicator: "#FFF28B82");

    public static bool IsSupported(string? theme) =>
        !string.IsNullOrWhiteSpace(theme) &&
        SupportedThemeIds.Contains(theme.Trim(), StringComparer.OrdinalIgnoreCase);

    public static bool IsBuiltIn(string? theme) =>
        !string.IsNullOrWhiteSpace(theme) &&
        BuiltInThemeIds.Contains(theme.Trim(), StringComparer.OrdinalIgnoreCase);

    public static ThemeTokens GetBuiltInPalette(string theme)
    {
        if (theme.Equals(Light, StringComparison.OrdinalIgnoreCase))
        {
            return LightPalette.Clone();
        }

        if (theme.Equals(Dark, StringComparison.OrdinalIgnoreCase))
        {
            return DarkPalette.Clone();
        }

        if (theme.Equals(Charcoal, StringComparison.OrdinalIgnoreCase))
        {
            return CharcoalPalette.Clone();
        }

        throw new InvalidDataException($"Unsupported built-in appearance theme: {theme}");
    }

    public static ThemeTokens Resolve(string theme, ThemeTokens? customTheme, ThemeTokens? systemDesktopPalette = null)
    {
        if (string.IsNullOrWhiteSpace(theme))
        {
            throw new InvalidDataException("appearance_theme must be 'light', 'dark', 'charcoal', 'system_desktop', or 'custom'.");
        }

        var normalized = theme.Trim();
        if (normalized.Equals(SystemDesktop, StringComparison.OrdinalIgnoreCase))
        {
            var palette = systemDesktopPalette?.Clone() ?? LightPalette.Clone();
            palette.Validate("system_desktop");
            return palette;
        }

        if (normalized.Equals(Custom, StringComparison.OrdinalIgnoreCase))
        {
            if (customTheme is null)
            {
                throw new InvalidDataException("appearance_theme 'custom' requires a custom_theme color palette.");
            }

            var merged = LightPalette.MergeOverlay(customTheme);
            merged.Validate("custom_theme");
            return merged;
        }

        var builtIn = GetBuiltInPalette(normalized);
        builtIn.Validate(normalized);
        return builtIn;
    }

    public static ThemeTokens Create(
        string windowBackground,
        string surfaceBackground,
        string elevatedBackground,
        string textPrimary,
        string textSecondary,
        string border,
        string accent,
        string accentText,
        string imageBackground,
        string articleTextBackground,
        string articleTextForeground,
        string selectedBackground,
        string menuHoverBackground,
        string menuHoverText,
        string captionButtonHover,
        string windowBorder,
        string liveIndicator,
        string? titleBarBackground = null,
        string? sidebarBackground = null,
        string? textMuted = null,
        string? accentHover = null,
        string? accentPressed = null,
        string? highlight = null,
        string? danger = null,
        string? closeButtonHover = null,
        string? closeButtonHoverForeground = null,
        string? titleBarForeground = null,
        string? titleBarInactiveForeground = null,
        string? windowBorderActive = null)
    {
        return new ThemeTokens
        {
            WindowBackground = windowBackground,
            TitleBarBackground = titleBarBackground ?? windowBackground,
            TitleBarForeground = titleBarForeground ?? textPrimary,
            TitleBarInactiveForeground = titleBarInactiveForeground ?? textSecondary,
            SidebarBackground = sidebarBackground ?? surfaceBackground,
            SurfaceBackground = surfaceBackground,
            ElevatedBackground = elevatedBackground,
            TextPrimary = textPrimary,
            TextSecondary = textSecondary,
            TextMuted = textMuted ?? textSecondary,
            Accent = accent,
            AccentHover = accentHover ?? menuHoverBackground,
            AccentPressed = accentPressed ?? accent,
            AccentText = accentText,
            Border = border,
            WindowBorder = windowBorder,
            WindowBorderActive = windowBorderActive ?? accent,
            Highlight = highlight ?? selectedBackground,
            LiveIndicator = liveIndicator,
            Danger = danger ?? "#FFE81123",
            CloseButtonHover = closeButtonHover ?? "#FFE81123",
            CloseButtonHoverForeground = closeButtonHoverForeground ?? "#FFFFFFFF",
            CaptionButtonHover = captionButtonHover,
            ImageBackground = imageBackground,
            ArticleTextBackground = articleTextBackground,
            ArticleTextForeground = articleTextForeground,
            SelectedBackground = selectedBackground,
            MenuHoverBackground = menuHoverBackground,
            MenuHoverText = menuHoverText
        };
    }
}
