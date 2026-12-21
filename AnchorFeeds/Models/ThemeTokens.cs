using System.Globalization;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using YamlDotNet.Serialization;

namespace AnchorFeeds.Models;

/// <summary>
/// Semantic color palette tokens. Skins consume these brushes. A skin may ship an
/// optional <c>default_theme</c> palette with the same YAML/JSON shape.
/// </summary>
public sealed class ThemeTokens
{
    private static readonly Regex HexColorPattern = new(
        "^#(?:[0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    [YamlMember(Alias = "window_background")]
    [JsonPropertyName("window_background")]
    public string WindowBackground { get; set; } = string.Empty;

    [YamlMember(Alias = "title_bar_background")]
    [JsonPropertyName("title_bar_background")]
    public string TitleBarBackground { get; set; } = string.Empty;

    [YamlMember(Alias = "title_bar_foreground")]
    [JsonPropertyName("title_bar_foreground")]
    public string TitleBarForeground { get; set; } = string.Empty;

    [YamlMember(Alias = "title_bar_inactive_foreground")]
    [JsonPropertyName("title_bar_inactive_foreground")]
    public string TitleBarInactiveForeground { get; set; } = string.Empty;

    [YamlMember(Alias = "sidebar_background")]
    [JsonPropertyName("sidebar_background")]
    public string SidebarBackground { get; set; } = string.Empty;

    [YamlMember(Alias = "surface_background")]
    [JsonPropertyName("surface_background")]
    public string SurfaceBackground { get; set; } = string.Empty;

    [YamlMember(Alias = "elevated_background")]
    [JsonPropertyName("elevated_background")]
    public string ElevatedBackground { get; set; } = string.Empty;

    [YamlMember(Alias = "text_primary")]
    [JsonPropertyName("text_primary")]
    public string TextPrimary { get; set; } = string.Empty;

    [YamlMember(Alias = "text_secondary")]
    [JsonPropertyName("text_secondary")]
    public string TextSecondary { get; set; } = string.Empty;

    [YamlMember(Alias = "text_muted")]
    [JsonPropertyName("text_muted")]
    public string TextMuted { get; set; } = string.Empty;

    [YamlMember(Alias = "accent")]
    [JsonPropertyName("accent")]
    public string Accent { get; set; } = string.Empty;

    [YamlMember(Alias = "accent_hover")]
    [JsonPropertyName("accent_hover")]
    public string AccentHover { get; set; } = string.Empty;

    [YamlMember(Alias = "accent_pressed")]
    [JsonPropertyName("accent_pressed")]
    public string AccentPressed { get; set; } = string.Empty;

    [YamlMember(Alias = "accent_text")]
    [JsonPropertyName("accent_text")]
    public string AccentText { get; set; } = string.Empty;

    [YamlMember(Alias = "border")]
    [JsonPropertyName("border")]
    public string Border { get; set; } = string.Empty;

    [YamlMember(Alias = "window_border")]
    [JsonPropertyName("window_border")]
    public string WindowBorder { get; set; } = string.Empty;

    [YamlMember(Alias = "window_border_active")]
    [JsonPropertyName("window_border_active")]
    public string WindowBorderActive { get; set; } = string.Empty;

    [YamlMember(Alias = "highlight")]
    [JsonPropertyName("highlight")]
    public string Highlight { get; set; } = string.Empty;

    [YamlMember(Alias = "live_indicator")]
    [JsonPropertyName("live_indicator")]
    public string LiveIndicator { get; set; } = string.Empty;

    [YamlMember(Alias = "danger")]
    [JsonPropertyName("danger")]
    public string Danger { get; set; } = string.Empty;

    [YamlMember(Alias = "close_button_hover")]
    [JsonPropertyName("close_button_hover")]
    public string CloseButtonHover { get; set; } = string.Empty;

    [YamlMember(Alias = "close_button_hover_foreground")]
    [JsonPropertyName("close_button_hover_foreground")]
    public string CloseButtonHoverForeground { get; set; } = string.Empty;

    [YamlMember(Alias = "caption_button_hover")]
    [JsonPropertyName("caption_button_hover")]
    public string CaptionButtonHover { get; set; } = string.Empty;

    [YamlMember(Alias = "image_background")]
    [JsonPropertyName("image_background")]
    public string ImageBackground { get; set; } = string.Empty;

    [YamlMember(Alias = "article_text_background")]
    [JsonPropertyName("article_text_background")]
    public string ArticleTextBackground { get; set; } = string.Empty;

    [YamlMember(Alias = "article_text_foreground")]
    [JsonPropertyName("article_text_foreground")]
    public string ArticleTextForeground { get; set; } = string.Empty;

    [YamlMember(Alias = "selected_background")]
    [JsonPropertyName("selected_background")]
    public string SelectedBackground { get; set; } = string.Empty;

    [YamlMember(Alias = "menu_hover_background")]
    [JsonPropertyName("menu_hover_background")]
    public string MenuHoverBackground { get; set; } = string.Empty;

    [YamlMember(Alias = "menu_hover_text")]
    [JsonPropertyName("menu_hover_text")]
    public string MenuHoverText { get; set; } = string.Empty;

    public static IReadOnlyList<string> RequiredTokenNames { get; } =
    [
        nameof(WindowBackground),
        nameof(TitleBarBackground),
        nameof(TitleBarForeground),
        nameof(TitleBarInactiveForeground),
        nameof(SidebarBackground),
        nameof(SurfaceBackground),
        nameof(ElevatedBackground),
        nameof(TextPrimary),
        nameof(TextSecondary),
        nameof(TextMuted),
        nameof(Accent),
        nameof(AccentHover),
        nameof(AccentPressed),
        nameof(AccentText),
        nameof(Border),
        nameof(WindowBorder),
        nameof(WindowBorderActive),
        nameof(Highlight),
        nameof(LiveIndicator),
        nameof(Danger),
        nameof(CloseButtonHover),
        nameof(CloseButtonHoverForeground),
        nameof(CaptionButtonHover),
        nameof(ImageBackground),
        nameof(ArticleTextBackground),
        nameof(ArticleTextForeground),
        nameof(SelectedBackground),
        nameof(MenuHoverBackground),
        nameof(MenuHoverText)
    ];

    public ThemeTokens Clone() => new()
    {
        WindowBackground = WindowBackground,
        TitleBarBackground = TitleBarBackground,
        TitleBarForeground = TitleBarForeground,
        TitleBarInactiveForeground = TitleBarInactiveForeground,
        SidebarBackground = SidebarBackground,
        SurfaceBackground = SurfaceBackground,
        ElevatedBackground = ElevatedBackground,
        TextPrimary = TextPrimary,
        TextSecondary = TextSecondary,
        TextMuted = TextMuted,
        Accent = Accent,
        AccentHover = AccentHover,
        AccentPressed = AccentPressed,
        AccentText = AccentText,
        Border = Border,
        WindowBorder = WindowBorder,
        WindowBorderActive = WindowBorderActive,
        Highlight = Highlight,
        LiveIndicator = LiveIndicator,
        Danger = Danger,
        CloseButtonHover = CloseButtonHover,
        CloseButtonHoverForeground = CloseButtonHoverForeground,
        CaptionButtonHover = CaptionButtonHover,
        ImageBackground = ImageBackground,
        ArticleTextBackground = ArticleTextBackground,
        ArticleTextForeground = ArticleTextForeground,
        SelectedBackground = SelectedBackground,
        MenuHoverBackground = MenuHoverBackground,
        MenuHoverText = MenuHoverText
    };

    public ThemeTokens MergeOverlay(ThemeTokens? overlay)
    {
        if (overlay is null)
        {
            return Clone();
        }

        var merged = Clone();
        foreach (var property in typeof(ThemeTokens).GetProperties())
        {
            if (property.PropertyType != typeof(string) || !property.CanRead || !property.CanWrite)
            {
                continue;
            }

            var overlayValue = property.GetValue(overlay) as string;
            if (!string.IsNullOrWhiteSpace(overlayValue))
            {
                property.SetValue(merged, overlayValue.Trim());
            }
        }

        return merged;
    }

    public bool HasAnyValue() =>
        ToDictionary().Values.Any(value => !string.IsNullOrWhiteSpace(value));

    public void Validate(string context)
    {
        foreach (var name in RequiredTokenNames)
        {
            var value = typeof(ThemeTokens).GetProperty(name)?.GetValue(this) as string;
            if (string.IsNullOrWhiteSpace(value) || !HexColorPattern.IsMatch(value.Trim()))
            {
                throw new InvalidDataException(
                    $"{context} token '{ToYamlName(name)}' must be a hex color such as '#FF2563A6'.");
            }
        }
    }

    public IReadOnlyDictionary<string, string> ToDictionary() =>
        RequiredTokenNames.ToDictionary(
            name => name,
            name => (typeof(ThemeTokens).GetProperty(name)?.GetValue(this) as string ?? string.Empty).Trim(),
            StringComparer.Ordinal);

    public static bool IsHexColor(string? value) =>
        !string.IsNullOrWhiteSpace(value) && HexColorPattern.IsMatch(value.Trim());

    private static string ToYamlName(string propertyName) =>
        string.Concat(propertyName.Select((character, index) =>
            index > 0 && char.IsUpper(character)
                ? "_" + char.ToLower(character, CultureInfo.InvariantCulture)
                : char.ToLower(character, CultureInfo.InvariantCulture).ToString()));
}
