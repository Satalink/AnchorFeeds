using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using AnchorFeeds.Models;

namespace AnchorFeeds.Services;

/// <summary>
/// Live skin layout values bound by the main window. Colors still come from theme brushes.
/// </summary>
public sealed class SkinState : INotifyPropertyChanged
{
    public static SkinState Current { get; } = new();

    private SkinState()
    {
        Apply(SkinCatalog.ClassicSkin, SkinComposition.Compose(ThemeCatalog.LightPalette, SkinCatalog.ClassicSkin.Tokens));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string PlayerBarStyle { get; private set; } = "classic";
    public bool ShowOnAirBadge { get; private set; }
    public bool IsAudioPlaying { get; private set; }
    public Visibility OnAirVisibility => ShowOnAirBadge && IsAudioPlaying ? Visibility.Visible : Visibility.Collapsed;
    public string PlayerCaption { get; private set; } = string.Empty;
    public Visibility PlayerCaptionVisibility =>
        string.IsNullOrEmpty(PlayerCaption) ? Visibility.Collapsed : Visibility.Visible;
    public FontFamily HeadlineFont { get; private set; } = new("Segoe UI");
    public FontFamily BodyFont { get; private set; } = new("Segoe UI");
    public double PlayerTitleFontSize { get; private set; } = 24;
    public double ListTitleFontSize { get; private set; } = 12;
    public Thickness ListItemPadding { get; private set; } = new(8, 7, 8, 7);
    public Thickness ListItemMargin { get; private set; }
    public CornerRadius ListItemCornerRadius { get; private set; }
    public Brush ListItemBackground { get; private set; } = Brushes.Transparent;
    public Thickness ListItemBorderThickness { get; private set; } = new(0, 0, 0, 1);
    public Brush LibraryBackground { get; private set; } = Brushes.Transparent;
    public Thickness PaneMargin { get; private set; }
    public Thickness PlayerPadding { get; private set; } = new(22);
    public Thickness ReadingPadding { get; private set; } = new(10);
    public CornerRadius PlayerBarCornerRadius { get; private set; }
    public Thickness PlayerBarPadding { get; private set; }
    public Thickness PlayerBarMargin { get; private set; }
    public Brush PlayerBarBackground { get; private set; } = Brushes.Transparent;
    public Brush PlayerBarBorderBrush { get; private set; } = Brushes.Transparent;
    public Thickness PlayerBarBorderThickness { get; private set; }
    public Effect? PlayerBarEffect { get; private set; }
    public Effect? CardEffect { get; private set; }
    public Brush TitleBarBackground { get; private set; } = Brushes.Transparent;
    public string EffectiveBackdrop { get; private set; } = "none";

    public void SetAudioPlaying(bool isPlaying)
    {
        if (IsAudioPlaying == isPlaying)
        {
            return;
        }

        IsAudioPlaying = isPlaying;
        Raise();
    }

    public void SetEffectiveBackdrop(string effectiveMode)
    {
        EffectiveBackdrop = effectiveMode;
        TitleBarBackground = WindowBackdropPolicy.UsesSystemBackdrop(effectiveMode)
            ? Brushes.Transparent
            : ResourceBrush("TitleBarBackgroundBrush");
        Raise();
    }

    public void Apply(SkinDefinition skin, SkinCompositionResult composition)
    {
        var tokens = skin.Tokens;
        PlayerBarStyle = tokens.PlayerBarStyle.Trim().ToLowerInvariant();
        ShowOnAirBadge = tokens.ShowOnAirBadge;
        HeadlineFont = new FontFamily(tokens.HeadlineFontFamily);
        BodyFont = new FontFamily(tokens.BodyFontFamily);
        PlayerTitleFontSize = tokens.PlayerTitleFontSize;
        ListTitleFontSize = tokens.ListItemStyle.Trim().ToLowerInvariant() switch
        {
            "card" => 15,
            "editorial" => 16,
            "structured" => 13,
            _ => 12
        };

        ApplyListStyle(tokens);
        ApplyPlayerBar(tokens);
        PlayerPadding = tokens.ListItemStyle.Equals("editorial", StringComparison.OrdinalIgnoreCase)
            ? new Thickness(28)
            : tokens.PlayerBarStyle.Equals("broadcast", StringComparison.OrdinalIgnoreCase)
                ? new Thickness(16)
                : new Thickness(22);
        ReadingPadding = tokens.ListItemStyle.Equals("editorial", StringComparison.OrdinalIgnoreCase)
            ? new Thickness(18, 14, 18, 14)
            : new Thickness(10);
        PaneMargin = tokens.SidebarStyle.Equals("floating", StringComparison.OrdinalIgnoreCase)
            ? new Thickness(0, 0, 2, 0)
            : new Thickness(0);
        CardEffect = CreateShadow(tokens.CardElevation);
        PlayerCaption = PlayerBarStyle switch
        {
            "broadcast" => "News Anchor voice",
            "editorial" => "News Anchor",
            _ => string.Empty
        };
        TitleBarBackground = WindowBackdropPolicy.UsesSystemBackdrop(EffectiveBackdrop)
            ? Brushes.Transparent
            : ResourceBrush("TitleBarBackgroundBrush");
        _ = composition;
        Raise();
    }

    private void ApplyListStyle(SkinTokens tokens)
    {
        switch (tokens.ListItemStyle.Trim().ToLowerInvariant())
        {
            case "card":
                ListItemPadding = new Thickness(12, 10, 12, 10);
                ListItemMargin = new Thickness(8, 6, 8, 6);
                ListItemCornerRadius = new CornerRadius(tokens.CardCornerRadius);
                ListItemBackground = ResourceBrush("ElevatedBackgroundBrush");
                ListItemBorderThickness = new Thickness(tokens.BorderThickness);
                LibraryBackground = Brushes.Transparent;
                break;
            case "editorial":
                ListItemPadding = new Thickness(12, 12, 12, 12);
                ListItemMargin = new Thickness(4, 2, 8, 2);
                ListItemCornerRadius = new CornerRadius(0);
                ListItemBackground = Brushes.Transparent;
                ListItemBorderThickness = new Thickness(0, 0, 0, tokens.BorderThickness);
                LibraryBackground = ResourceBrush("SurfaceBackgroundBrush");
                break;
            case "structured":
                ListItemPadding = new Thickness(8, 6, 8, 6);
                ListItemMargin = new Thickness(4, 3, 4, 3);
                ListItemCornerRadius = new CornerRadius(tokens.CardCornerRadius);
                ListItemBackground = ResourceBrush("ElevatedBackgroundBrush");
                ListItemBorderThickness = new Thickness(tokens.BorderThickness);
                LibraryBackground = ResourceBrush("SurfaceBackgroundBrush");
                break;
            default:
                ListItemPadding = new Thickness(8, 7, 8, 7);
                ListItemMargin = new Thickness(0);
                ListItemCornerRadius = new CornerRadius(0);
                ListItemBackground = Brushes.Transparent;
                ListItemBorderThickness = new Thickness(0, 0, 0, 1);
                LibraryBackground = ResourceBrush("SurfaceBackgroundBrush");
                break;
        }
    }

    private void ApplyPlayerBar(SkinTokens tokens)
    {
        var radius = tokens.CardCornerRadius;
        switch (tokens.PlayerBarStyle.Trim().ToLowerInvariant())
        {
            case "broadcast":
                PlayerBarCornerRadius = new CornerRadius(Math.Min(radius, 4));
                PlayerBarPadding = new Thickness(10, 8, 10, 8);
                PlayerBarMargin = new Thickness(0, 10, 0, 0);
                PlayerBarBackground = ResourceBrush("ElevatedBackgroundBrush");
                PlayerBarBorderBrush = ResourceBrush("BorderBrush");
                PlayerBarBorderThickness = new Thickness(tokens.BorderThickness);
                PlayerBarEffect = null;
                break;
            case "glass":
                PlayerBarCornerRadius = new CornerRadius(28);
                PlayerBarPadding = new Thickness(14, 8, 14, 8);
                PlayerBarMargin = new Thickness(4, 10, 4, 2);
                PlayerBarBackground = ResourceBrush("ElevatedBackgroundBrush");
                PlayerBarBorderBrush = ResourceBrush("BorderBrush");
                PlayerBarBorderThickness = new Thickness(tokens.BorderThickness);
                PlayerBarEffect = CreateShadow("layered");
                break;
            case "editorial":
                PlayerBarCornerRadius = new CornerRadius(0);
                PlayerBarPadding = new Thickness(8, 4, 8, 4);
                PlayerBarMargin = new Thickness(0);
                PlayerBarBackground = ResourceBrush("SurfaceBackgroundBrush");
                PlayerBarBorderBrush = ResourceBrush("AccentBrush");
                PlayerBarBorderThickness = new Thickness(0, 1, 0, 0);
                PlayerBarEffect = null;
                break;
            default:
                PlayerBarCornerRadius = new CornerRadius(0);
                PlayerBarPadding = new Thickness(0);
                PlayerBarMargin = new Thickness(0);
                PlayerBarBackground = Brushes.Transparent;
                PlayerBarBorderBrush = Brushes.Transparent;
                PlayerBarBorderThickness = new Thickness(0);
                PlayerBarEffect = null;
                break;
        }
    }

    private static Effect? CreateShadow(string elevation) =>
        elevation.Trim().ToLowerInvariant() switch
        {
            "layered" => new DropShadowEffect
            {
                BlurRadius = 24,
                ShadowDepth = 0,
                Opacity = 0.28,
                Color = Colors.Black
            },
            "subtle" => new DropShadowEffect
            {
                BlurRadius = 16,
                ShadowDepth = 1,
                Opacity = 0.18,
                Color = Colors.Black
            },
            _ => null
        };

    private static Brush ResourceBrush(string key) =>
        Application.Current?.Resources[key] as Brush ?? Brushes.Transparent;

    private void Raise() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
}
