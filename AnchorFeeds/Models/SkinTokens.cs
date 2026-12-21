namespace AnchorFeeds.Models;

/// <summary>
/// Structural and visual tokens owned by a skin: typography, shape, density, chrome, and backdrop.
/// Colors stay on <see cref="ThemeTokens"/>.
/// </summary>
public sealed class SkinTokens
{
    public string HeadlineFontFamily { get; init; } = "Segoe UI";
    public double HeadlineFontSize { get; init; } = 18;
    public string BodyFontFamily { get; init; } = "Segoe UI";
    public double BodyFontSize { get; init; } = 12;
    public double CardCornerRadius { get; init; } = 8;
    public double ButtonCornerRadius { get; init; }
    public double InputCornerRadius { get; init; }
    public double WindowCornerRadius { get; init; }
    public double ContentSpacing { get; init; } = 16;
    public double ControlSpacing { get; init; } = 8;
    public double BorderThickness { get; init; } = 1;
    public string CardElevation { get; init; } = "none";
    public string PlayerBarStyle { get; init; } = "classic";
    public string BackdropCapability { get; init; } = "none";
    public double TitleBarHeight { get; init; } = 36;
    public double PlayerTitleFontSize { get; init; } = 24;
    public bool ShowOnAirBadge { get; init; }
    public string SidebarStyle { get; init; } = "standard";
    public string ListItemStyle { get; init; } = "row";
    public double WindowTintOpacity { get; init; } = 1;
    public double PaneOpacity { get; init; } = 1;
    public double CardOpacity { get; init; } = 1;
    public double SelectedOpacity { get; init; } = 1;
    public double WindowBevelWidth { get; init; }
    public double WindowBevelStrength { get; init; }

    public bool UsesGlassMaterial =>
        BackdropCapability.Equals("acrylic", StringComparison.OrdinalIgnoreCase) ||
        BackdropCapability.Equals("mica", StringComparison.OrdinalIgnoreCase);

    public static IReadOnlyList<string> SupportedElevations { get; } = ["none", "subtle", "layered"];
    public static IReadOnlyList<string> SupportedPlayerBarStyles { get; } = ["classic", "broadcast", "glass", "editorial"];
    public static IReadOnlyList<string> SupportedBackdropCapabilities { get; } = ["none", "acrylic", "mica"];
    public static IReadOnlyList<string> SupportedSidebarStyles { get; } = ["standard", "contrast", "floating"];
    public static IReadOnlyList<string> SupportedListItemStyles { get; } = ["row", "structured", "card", "editorial"];

    public void Validate(string context)
    {
        ValidateFontFamily(HeadlineFontFamily, context, "headline_font_family");
        ValidateFontFamily(BodyFontFamily, context, "body_font_family");
        ValidateRange(HeadlineFontSize, 10, 48, context, "headline_font_size");
        ValidateRange(BodyFontSize, 8, 32, context, "body_font_size");
        ValidateRange(CardCornerRadius, 0, 32, context, "card_corner_radius");
        ValidateRange(ButtonCornerRadius, 0, 32, context, "button_corner_radius");
        ValidateRange(InputCornerRadius, 0, 32, context, "input_corner_radius");
        ValidateRange(WindowCornerRadius, 0, 24, context, "window_corner_radius");
        ValidateRange(ContentSpacing, 0, 48, context, "content_spacing");
        ValidateRange(ControlSpacing, 0, 32, context, "control_spacing");
        ValidateRange(BorderThickness, 0, 8, context, "border_thickness");
        ValidateRange(TitleBarHeight, 24, 64, context, "title_bar_height");
        ValidateRange(PlayerTitleFontSize, 12, 48, context, "player_title_font_size");

        if (!SupportedElevations.Contains(CardElevation, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"{context} card_elevation must be 'none', 'subtle', or 'layered'.");
        }

        if (!SupportedPlayerBarStyles.Contains(PlayerBarStyle, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"{context} player_bar_style is not supported.");
        }

        if (!SupportedBackdropCapabilities.Contains(BackdropCapability, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"{context} backdrop_mode must be 'none', 'acrylic', or 'mica'.");
        }

        if (!SupportedSidebarStyles.Contains(SidebarStyle, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"{context} sidebar_style must be 'standard', 'contrast', or 'floating'.");
        }

        if (!SupportedListItemStyles.Contains(ListItemStyle, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"{context} list_item_style must be 'row', 'structured', 'card', or 'editorial'.");
        }

        ValidateRange(WindowTintOpacity, 0.12, 1, context, "window_tint_opacity");
        ValidateRange(PaneOpacity, 0.35, 1, context, "pane_opacity");
        ValidateRange(CardOpacity, 0.45, 1, context, "card_opacity");
        ValidateRange(SelectedOpacity, 0.60, 1, context, "selected_opacity");
        ValidateRange(WindowBevelWidth, 0, 30, context, "window_bevel_width");
        ValidateRange(WindowBevelStrength, 0, 1, context, "window_bevel_strength");
    }

    private static void ValidateFontFamily(string? value, string context, string tokenName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidDataException($"{context} {tokenName} must be a non-empty font family.");
        }
    }

    private static void ValidateRange(double value, double min, double max, string context, string tokenName)
    {
        if (!double.IsFinite(value) || value < min || value > max)
        {
            throw new InvalidDataException($"{context} {tokenName} must be between {min} and {max}.");
        }
    }
}

public sealed class SkinDefinition
{
    public required string Id { get; init; }
    public required string DisplayName { get; init; }
    public required string ResourcePath { get; init; }
    public required SkinTokens Tokens { get; init; }
    public bool IsBuiltIn { get; init; }
    public string? SourcePath { get; init; }
    public ThemeTokens? DefaultTheme { get; init; }

    public bool HasDefaultTheme => DefaultTheme is not null;
}

/// <summary>
/// Optional token overrides from a user skin manifest. Missing values inherit Classic.
/// </summary>
public sealed class SkinTokenOverrides
{
    public string? HeadlineFontFamily { get; set; }
    public double? HeadlineFontSize { get; set; }
    public string? BodyFontFamily { get; set; }
    public double? BodyFontSize { get; set; }
    public double? CardCornerRadius { get; set; }
    public double? ButtonCornerRadius { get; set; }
    public double? InputCornerRadius { get; set; }
    public double? WindowCornerRadius { get; set; }
    public double? ContentSpacing { get; set; }
    public double? ControlSpacing { get; set; }
    public double? BorderThickness { get; set; }
    public string? CardElevation { get; set; }
    public string? PlayerBarStyle { get; set; }
    public string? BackdropCapability { get; set; }
    public double? TitleBarHeight { get; set; }
    public double? PlayerTitleFontSize { get; set; }
    public bool? ShowOnAirBadge { get; set; }
    public string? SidebarStyle { get; set; }
    public string? ListItemStyle { get; set; }
    public double? WindowTintOpacity { get; set; }
    public double? PaneOpacity { get; set; }
    public double? CardOpacity { get; set; }
    public double? SelectedOpacity { get; set; }
    public double? WindowBevelWidth { get; set; }
    public double? WindowBevelStrength { get; set; }

    public SkinTokens MergeOnto(SkinTokens baseline) => new()
    {
        HeadlineFontFamily = FirstNonEmpty(HeadlineFontFamily, baseline.HeadlineFontFamily),
        HeadlineFontSize = HeadlineFontSize ?? baseline.HeadlineFontSize,
        BodyFontFamily = FirstNonEmpty(BodyFontFamily, baseline.BodyFontFamily),
        BodyFontSize = BodyFontSize ?? baseline.BodyFontSize,
        CardCornerRadius = CardCornerRadius ?? baseline.CardCornerRadius,
        ButtonCornerRadius = ButtonCornerRadius ?? baseline.ButtonCornerRadius,
        InputCornerRadius = InputCornerRadius ?? baseline.InputCornerRadius,
        WindowCornerRadius = WindowCornerRadius ?? baseline.WindowCornerRadius,
        ContentSpacing = ContentSpacing ?? baseline.ContentSpacing,
        ControlSpacing = ControlSpacing ?? baseline.ControlSpacing,
        BorderThickness = BorderThickness ?? baseline.BorderThickness,
        CardElevation = FirstNonEmpty(CardElevation, baseline.CardElevation),
        PlayerBarStyle = FirstNonEmpty(PlayerBarStyle, baseline.PlayerBarStyle),
        BackdropCapability = FirstNonEmpty(BackdropCapability, baseline.BackdropCapability),
        TitleBarHeight = TitleBarHeight ?? baseline.TitleBarHeight,
        PlayerTitleFontSize = PlayerTitleFontSize ?? baseline.PlayerTitleFontSize,
        ShowOnAirBadge = ShowOnAirBadge ?? baseline.ShowOnAirBadge,
        SidebarStyle = FirstNonEmpty(SidebarStyle, baseline.SidebarStyle),
        ListItemStyle = FirstNonEmpty(ListItemStyle, baseline.ListItemStyle),
        WindowTintOpacity = WindowTintOpacity ?? baseline.WindowTintOpacity,
        PaneOpacity = PaneOpacity ?? baseline.PaneOpacity,
        CardOpacity = CardOpacity ?? baseline.CardOpacity,
        SelectedOpacity = SelectedOpacity ?? baseline.SelectedOpacity,
        WindowBevelWidth = WindowBevelWidth ?? baseline.WindowBevelWidth,
        WindowBevelStrength = WindowBevelStrength ?? baseline.WindowBevelStrength
    };

    private static string FirstNonEmpty(string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
}
