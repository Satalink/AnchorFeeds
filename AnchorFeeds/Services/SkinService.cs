using System.Windows;
using System.Windows.Media;
using AnchorFeeds.Models;

namespace AnchorFeeds.Services;

public static class SkinService
{
    private static ResourceDictionary? _loadedSkinDictionary;
    private static string _currentSkin = SkinCatalog.DefaultSkin;

    public static string CurrentSkin => _currentSkin;
    public static SkinDefinition CurrentDefinition { get; private set; } = SkinCatalog.ClassicSkin;

    public static event EventHandler? SkinChanged;

    public static SkinDefinition Apply(string? skin)
    {
        var definition = SkinCatalog.ResolveOrDefault(skin);
        if (!SkinCatalog.IsSupported(skin) && !string.IsNullOrWhiteSpace(skin) &&
            !skin.Equals(SkinCatalog.DefaultSkin, StringComparison.OrdinalIgnoreCase))
        {
            DiagnosticLog.Write("Skins", $"Skin '{skin}' is unavailable. Falling back to Classic.");
        }

        LoadDictionary(definition);
        _currentSkin = definition.Id;
        CurrentDefinition = definition;
        ApplyTokens(definition.Tokens);
        SkinChanged?.Invoke(null, EventArgs.Empty);
        return definition;
    }

    private static void LoadDictionary(SkinDefinition definition)
    {
        if (Application.Current is null)
        {
            return;
        }

        var resources = Application.Current.Resources;
        if (_loadedSkinDictionary is not null)
        {
            resources.MergedDictionaries.Remove(_loadedSkinDictionary);
            _loadedSkinDictionary = null;
        }

        var dictionary = new ResourceDictionary
        {
            Source = new Uri(definition.ResourcePath, UriKind.Relative)
        };
        resources.MergedDictionaries.Add(dictionary);
        _loadedSkinDictionary = dictionary;
    }

    public static void ApplyTokens(SkinTokens tokens)
    {
        tokens.Validate("skin");
        var composition = SkinComposition.Compose(ThemeService.CurrentPalette, tokens);

        if (Application.Current is null)
        {
            SkinState.Current.Apply(CurrentSkinDefinition(tokens), composition);
            return;
        }

        ThemeService.ReapplyCurrent();
        var resources = Application.Current.Resources;
        resources["HeadlineFontFamily"] = new FontFamily(tokens.HeadlineFontFamily);
        resources["HeadlineFontSize"] = tokens.HeadlineFontSize;
        resources["BodyFontFamily"] = new FontFamily(tokens.BodyFontFamily);
        resources["BodyFontSize"] = tokens.BodyFontSize;
        resources["PlayerTitleFontSize"] = tokens.PlayerTitleFontSize;
        resources["CardCornerRadius"] = new CornerRadius(tokens.CardCornerRadius);
        resources["ButtonCornerRadius"] = new CornerRadius(tokens.ButtonCornerRadius);
        resources["InputCornerRadius"] = new CornerRadius(tokens.InputCornerRadius);
        resources["WindowCornerRadius"] = new CornerRadius(tokens.WindowCornerRadius);
        resources["ContentSpacing"] = tokens.ContentSpacing;
        resources["ContentMargin"] = new Thickness(tokens.ContentSpacing);
        resources["ControlSpacing"] = tokens.ControlSpacing;
        resources["SkinBorderThickness"] = new Thickness(tokens.BorderThickness);
        resources["CardElevation"] = tokens.CardElevation;
        resources["PlayerBarStyle"] = tokens.PlayerBarStyle;
        resources["BackdropCapability"] = tokens.BackdropCapability;
        resources["BackdropMode"] = tokens.BackdropCapability;
        resources["TitleBarHeight"] = tokens.TitleBarHeight;
        resources["TitleBarCaptionHeight"] = tokens.TitleBarHeight;
        resources["TitleBarFontSize"] = tokens.TitleBarHeight < 34 ? 12d : 13d;
        resources["ShowOnAirBadge"] = tokens.ShowOnAirBadge;
        resources["SidebarStyle"] = tokens.SidebarStyle;
        resources["ListItemStyle"] = tokens.ListItemStyle;
        resources["SidebarBackgroundBrush"] = Brush(composition.SidebarBackground);
        resources["SidebarForegroundBrush"] = Brush(composition.SidebarForeground);
        resources["SidebarMutedBrush"] = Brush(composition.SidebarMuted);
        resources["SidebarBorderBrush"] = Brush(composition.SidebarBorder);
        resources["SidebarHoverBrush"] = Brush(composition.SidebarHover);
        resources["NavButtonBackgroundBrush"] = Brush(composition.NavButtonBackground);
        resources["NavButtonForegroundBrush"] = Brush(composition.NavButtonForeground);
        resources["PrimaryActionBackgroundBrush"] = Brush(composition.PrimaryActionBackground);
        resources["PrimaryActionForegroundBrush"] = Brush(composition.PrimaryActionForeground);
        resources["WindowTintOpacity"] = tokens.WindowTintOpacity;
        resources["PaneOpacity"] = tokens.PaneOpacity;
        resources["CardOpacity"] = tokens.CardOpacity;
        resources["SelectedOpacity"] = tokens.SelectedOpacity;
        resources["WindowBevelWidth"] = tokens.WindowBevelWidth;
        resources["WindowBevelStrength"] = tokens.WindowBevelStrength;
        GlassMaterial.ApplyToResources(tokens, ThemeService.CurrentPalette, WindowBackdropService.LastEffectiveMode);
        ApplyBevelResources(tokens);
        SkinState.Current.Apply(CurrentSkinDefinition(tokens), composition);
    }

    public static void RefreshMaterial()
    {
        ApplyTokens(CurrentDefinition.Tokens);
    }

    private static SkinDefinition CurrentSkinDefinition(SkinTokens tokens) => new()
    {
        Id = CurrentDefinition.Id,
        DisplayName = CurrentDefinition.DisplayName,
        ResourcePath = CurrentDefinition.ResourcePath,
        Tokens = tokens,
        IsBuiltIn = CurrentDefinition.IsBuiltIn,
        DefaultTheme = CurrentDefinition.DefaultTheme
    };

    private static void ApplyBevelResources(SkinTokens tokens)
    {
        if (Application.Current is null)
        {
            return;
        }

        var palette = WindowBevelComposition.Derive(
            ThemeService.CurrentPalette,
            tokens,
            active: true,
            WindowBackdropService.LastEffectiveMode);
        var resources = Application.Current.Resources;
        resources["WindowBevelSpecularBrush"] = Brush(palette.Specular);
        resources["WindowBevelFaceBrush"] = Brush(palette.Face);
        resources["WindowBevelShadowBrush"] = Brush(palette.Shadow);
        resources["WindowBevelWellBrush"] = Brush(palette.Well);
        resources["WindowBevelWellHighlightBrush"] = Brush(palette.WellHighlight);
        resources["WindowBevelOuterBrush"] = Brush(palette.Outer);
        resources["WindowBevelPadding"] = new Thickness(palette.Enabled ? palette.Width : 0);
    }

    private static SolidColorBrush Brush(string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }
}
