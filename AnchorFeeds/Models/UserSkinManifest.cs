using System.Text.Json.Serialization;
using YamlDotNet.Serialization;

namespace AnchorFeeds.Models;

/// <summary>
/// Pure data manifest for a user-created skin. The app maps these tokens onto resources
/// and never loads user XAML, scripts, or assemblies.
/// </summary>
public sealed class UserSkinManifest
{
    [YamlMember(Alias = "id")]
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [YamlMember(Alias = "display_name")]
    [JsonPropertyName("display_name")]
    public string? DisplayName { get; set; }

    [YamlMember(Alias = "tokens")]
    [JsonPropertyName("tokens")]
    public UserSkinTokenManifest? Tokens { get; set; }

    [YamlMember(Alias = "default_theme")]
    [JsonPropertyName("default_theme")]
    public ThemeTokens? DefaultTheme { get; set; }
}

public sealed class UserSkinTokenManifest
{
    [YamlMember(Alias = "headline_font_family")]
    [JsonPropertyName("headline_font_family")]
    public string? HeadlineFontFamily { get; set; }

    [YamlMember(Alias = "headline_font_size")]
    [JsonPropertyName("headline_font_size")]
    public double? HeadlineFontSize { get; set; }

    [YamlMember(Alias = "body_font_family")]
    [JsonPropertyName("body_font_family")]
    public string? BodyFontFamily { get; set; }

    [YamlMember(Alias = "body_font_size")]
    [JsonPropertyName("body_font_size")]
    public double? BodyFontSize { get; set; }

    [YamlMember(Alias = "card_corner_radius")]
    [JsonPropertyName("card_corner_radius")]
    public double? CardCornerRadius { get; set; }

    [YamlMember(Alias = "button_corner_radius")]
    [JsonPropertyName("button_corner_radius")]
    public double? ButtonCornerRadius { get; set; }

    [YamlMember(Alias = "input_corner_radius")]
    [JsonPropertyName("input_corner_radius")]
    public double? InputCornerRadius { get; set; }

    [YamlMember(Alias = "window_corner_radius")]
    [JsonPropertyName("window_corner_radius")]
    public double? WindowCornerRadius { get; set; }

    [YamlMember(Alias = "content_spacing")]
    [JsonPropertyName("content_spacing")]
    public double? ContentSpacing { get; set; }

    [YamlMember(Alias = "control_spacing")]
    [JsonPropertyName("control_spacing")]
    public double? ControlSpacing { get; set; }

    [YamlMember(Alias = "border_thickness")]
    [JsonPropertyName("border_thickness")]
    public double? BorderThickness { get; set; }

    [YamlMember(Alias = "card_elevation")]
    [JsonPropertyName("card_elevation")]
    public string? CardElevation { get; set; }

    [YamlMember(Alias = "player_bar_style")]
    [JsonPropertyName("player_bar_style")]
    public string? PlayerBarStyle { get; set; }

    [YamlMember(Alias = "backdrop_capability")]
    [JsonPropertyName("backdrop_capability")]
    public string? BackdropCapability { get; set; }

    [YamlMember(Alias = "backdrop_mode")]
    [JsonPropertyName("backdrop_mode")]
    public string? BackdropMode { get; set; }

    [YamlMember(Alias = "title_bar_height")]
    [JsonPropertyName("title_bar_height")]
    public double? TitleBarHeight { get; set; }

    [YamlMember(Alias = "player_title_font_size")]
    [JsonPropertyName("player_title_font_size")]
    public double? PlayerTitleFontSize { get; set; }

    [YamlMember(Alias = "show_on_air_badge")]
    [JsonPropertyName("show_on_air_badge")]
    public bool? ShowOnAirBadge { get; set; }

    [YamlMember(Alias = "sidebar_style")]
    [JsonPropertyName("sidebar_style")]
    public string? SidebarStyle { get; set; }

    [YamlMember(Alias = "list_item_style")]
    [JsonPropertyName("list_item_style")]
    public string? ListItemStyle { get; set; }

    [YamlMember(Alias = "window_tint_opacity")]
    [JsonPropertyName("window_tint_opacity")]
    public double? WindowTintOpacity { get; set; }

    [YamlMember(Alias = "pane_opacity")]
    [JsonPropertyName("pane_opacity")]
    public double? PaneOpacity { get; set; }

    [YamlMember(Alias = "card_opacity")]
    [JsonPropertyName("card_opacity")]
    public double? CardOpacity { get; set; }

    [YamlMember(Alias = "selected_opacity")]
    [JsonPropertyName("selected_opacity")]
    public double? SelectedOpacity { get; set; }

    [YamlMember(Alias = "window_bevel_width")]
    [JsonPropertyName("window_bevel_width")]
    public double? WindowBevelWidth { get; set; }

    [YamlMember(Alias = "window_bevel_strength")]
    [JsonPropertyName("window_bevel_strength")]
    public double? WindowBevelStrength { get; set; }

    public SkinTokenOverrides ToOverrides() => new()
    {
        HeadlineFontFamily = HeadlineFontFamily,
        HeadlineFontSize = HeadlineFontSize,
        BodyFontFamily = BodyFontFamily,
        BodyFontSize = BodyFontSize,
        CardCornerRadius = CardCornerRadius,
        ButtonCornerRadius = ButtonCornerRadius,
        InputCornerRadius = InputCornerRadius,
        WindowCornerRadius = WindowCornerRadius,
        ContentSpacing = ContentSpacing,
        ControlSpacing = ControlSpacing,
        BorderThickness = BorderThickness,
        CardElevation = CardElevation,
        PlayerBarStyle = PlayerBarStyle,
        BackdropCapability = string.IsNullOrWhiteSpace(BackdropCapability) ? BackdropMode : BackdropCapability,
        TitleBarHeight = TitleBarHeight,
        PlayerTitleFontSize = PlayerTitleFontSize,
        ShowOnAirBadge = ShowOnAirBadge,
        SidebarStyle = SidebarStyle,
        ListItemStyle = ListItemStyle,
        WindowTintOpacity = WindowTintOpacity,
        PaneOpacity = PaneOpacity,
        CardOpacity = CardOpacity,
        SelectedOpacity = SelectedOpacity,
        WindowBevelWidth = WindowBevelWidth,
        WindowBevelStrength = WindowBevelStrength
    };
}
