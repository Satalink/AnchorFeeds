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

    [YamlMember(Alias = "title_bar_height")]
    [JsonPropertyName("title_bar_height")]
    public double? TitleBarHeight { get; set; }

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
        BackdropCapability = BackdropCapability,
        TitleBarHeight = TitleBarHeight
    };
}
