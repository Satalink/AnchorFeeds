using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AnchorFeeds.Services;

namespace AnchorFeeds.Controls;

/// <summary>
/// Outer raised chassis around custom WindowChrome windows. Decorative bevel layers
/// ignore hit-testing so edge and corner resize stay on the WindowChrome lip.
/// </summary>
public class WindowBevelFrame : ContentControl
{
    public static readonly DependencyProperty CompactBevelProperty =
        DependencyProperty.Register(
            nameof(CompactBevel),
            typeof(bool),
            typeof(WindowBevelFrame),
            new PropertyMetadata(false, OnCompactBevelChanged));

    private Window? _hostWindow;
    private Border? _chassis;
    private Border? _innerWell;
    private Border? _innerHighlight;
    private WindowBevelMiter? _miter;
    private string _effectiveBackdrop = "none";

    public bool CompactBevel
    {
        get => (bool)GetValue(CompactBevelProperty);
        set => SetValue(CompactBevelProperty, value);
    }

    static WindowBevelFrame()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(WindowBevelFrame),
            new FrameworkPropertyMetadata(typeof(WindowBevelFrame)));
    }

    public WindowBevelFrame()
    {
        Focusable = false;
        Loaded += WindowBevelFrame_Loaded;
        Unloaded += WindowBevelFrame_Unloaded;
    }

    public void ApplySurface(string effectiveBackdrop)
    {
        _effectiveBackdrop = string.IsNullOrWhiteSpace(effectiveBackdrop) ? "none" : effectiveBackdrop;
        RefreshChrome();
    }

    public void RefreshChrome()
    {
        if (_chassis is null || _innerWell is null)
        {
            return;
        }

        var window = _hostWindow ?? Window.GetWindow(this);
        var maximized = window?.WindowState == WindowState.Maximized;
        var tokens = SkinService.CurrentDefinition.Tokens;
        var skinBevelWidth = CompactBevel
            ? WindowBevelComposition.DialogWidth(tokens.WindowBevelWidth)
            : tokens.WindowBevelWidth;
        var bevelWidth = WindowBevelComposition.EffectiveWidth(skinBevelWidth, maximized);
        var palette = WindowBevelComposition.Derive(
            ThemeService.CurrentPalette,
            tokens,
            window?.IsActive != false,
            _effectiveBackdrop);
        var showBevel = palette.Enabled && bevelWidth > 0;
        var corner = maximized
            ? new CornerRadius(0)
            : Application.Current?.Resources["WindowCornerRadius"] as CornerRadius? ?? new CornerRadius(0);
        var innerCorner = new CornerRadius(Math.Max(0, corner.TopLeft - (showBevel ? 2 : 0)));

        Padding = new Thickness(0);
        Background = null;
        ClipToBounds = corner.TopLeft > 0;

        _chassis.CornerRadius = corner;
        _chassis.Padding = new Thickness(0);
        _chassis.BorderThickness = new Thickness(1);
        _chassis.Background = showBevel ? Brushes.Transparent : ResourceBrush("WindowBackgroundBrush");
        _chassis.IsHitTestVisible = false;
        if (showBevel)
        {
            _chassis.BorderBrush = Brush(palette.Outer);
            _innerWell.BorderBrush = Brush(palette.Well);
        }
        else
        {
            var borderKey = window?.IsActive == false ? "WindowBorderBrush" : "WindowBorderActiveBrush";
            _chassis.SetResourceReference(Border.BorderBrushProperty, borderKey);
            _innerWell.SetResourceReference(Border.BorderBrushProperty, borderKey);
        }

        if (_miter is not null)
        {
            _miter.IsHitTestVisible = false;
            _miter.Visibility = showBevel ? Visibility.Visible : Visibility.Collapsed;
            _miter.BevelWidth = showBevel ? bevelWidth : 0;
            _miter.CornerRadius = corner.TopLeft;
            _miter.OuterEdge = Parse(palette.OuterEdge);
            _miter.InnerEdge = Parse(palette.InnerEdge);
            _miter.InnerLip = Parse(palette.WellHighlight);
        }

        _innerWell.Margin = showBevel ? new Thickness(bevelWidth) : new Thickness(0);
        _innerWell.CornerRadius = innerCorner;
        _innerWell.BorderThickness = new Thickness(1);
        _innerWell.ClipToBounds = true;

        if (_innerHighlight is not null)
        {
            _innerHighlight.CornerRadius = innerCorner;
            _innerHighlight.BorderThickness = showBevel ? new Thickness(1) : new Thickness(0);
            _innerHighlight.BorderBrush = Brush(palette.WellHighlight);
            _innerHighlight.Visibility = showBevel ? Visibility.Visible : Visibility.Collapsed;
            _innerHighlight.IsHitTestVisible = false;
        }

        _innerWell.SetResourceReference(Border.BackgroundProperty, "WindowBackgroundBrush");
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _chassis = GetTemplateChild("PART_Chassis") as Border;
        _innerWell = GetTemplateChild("PART_InnerWell") as Border;
        _innerHighlight = GetTemplateChild("PART_InnerHighlight") as Border;
        _miter = GetTemplateChild("PART_Miter") as WindowBevelMiter;
        RefreshChrome();
    }

    private void WindowBevelFrame_Loaded(object sender, RoutedEventArgs e)
    {
        if (_hostWindow is { } previous)
        {
            previous.StateChanged -= HostWindow_Changed;
            previous.Activated -= HostWindow_Changed;
            previous.Deactivated -= HostWindow_Changed;
        }

        _hostWindow = Window.GetWindow(this);
        if (_hostWindow is { } window)
        {
            window.StateChanged += HostWindow_Changed;
            window.Activated += HostWindow_Changed;
            window.Deactivated += HostWindow_Changed;
        }

        SkinState.Current.PropertyChanged -= SkinState_PropertyChanged;
        AppearanceService.AppearanceChanged -= AppearanceService_AppearanceChanged;
        SkinState.Current.PropertyChanged += SkinState_PropertyChanged;
        AppearanceService.AppearanceChanged += AppearanceService_AppearanceChanged;
        _effectiveBackdrop = WindowBackdropService.LastEffectiveMode;
        RefreshChrome();
    }

    private void WindowBevelFrame_Unloaded(object sender, RoutedEventArgs e)
    {
        if (_hostWindow is { } window)
        {
            window.StateChanged -= HostWindow_Changed;
            window.Activated -= HostWindow_Changed;
            window.Deactivated -= HostWindow_Changed;
        }

        SkinState.Current.PropertyChanged -= SkinState_PropertyChanged;
        AppearanceService.AppearanceChanged -= AppearanceService_AppearanceChanged;
        _hostWindow = null;
    }

    private static void OnCompactBevelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is WindowBevelFrame frame)
        {
            frame.RefreshChrome();
        }
    }

    private void HostWindow_Changed(object? sender, EventArgs e) => RefreshChrome();

    private void SkinState_PropertyChanged(object? sender, PropertyChangedEventArgs e) => RefreshChrome();

    private void AppearanceService_AppearanceChanged(object? sender, EventArgs e)
    {
        _effectiveBackdrop = WindowBackdropService.LastEffectiveMode;
        RefreshChrome();
    }

    private static Brush ResourceBrush(string key) =>
        Application.Current?.Resources[key] as Brush ?? Brushes.Transparent;

    private static SolidColorBrush Brush(string color)
    {
        var brush = new SolidColorBrush(Parse(color));
        brush.Freeze();
        return brush;
    }

    private static Color Parse(string hex) =>
        (Color)ColorConverter.ConvertFromString(hex);
}
