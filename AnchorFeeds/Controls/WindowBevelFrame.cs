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
    private Window? _hostWindow;
    private Border? _chassis;
    private Border? _innerWell;
    private Border? _innerHighlight;
    private Border? _topHighlight;
    private Border? _leftHighlight;
    private Border? _bottomShadow;
    private Border? _rightShadow;
    private string _effectiveBackdrop = "none";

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
        var bevelWidth = WindowBevelComposition.EffectiveWidth(tokens.WindowBevelWidth, maximized);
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
        Background = CreateChassisBrush(palette, showBevel);
        ClipToBounds = corner.TopLeft > 0;

        _chassis.CornerRadius = corner;
        _chassis.Padding = showBevel ? new Thickness(bevelWidth) : new Thickness(0);
        _chassis.BorderThickness = new Thickness(1);
        _chassis.Background = CreateChassisBrush(palette, showBevel);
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

        var edge = showBevel ? Math.Max(2, Math.Round(bevelWidth * 0.12)) : 0;
        SetEdge(_topHighlight, showBevel, edge, CreateEdgeBrush(palette.Specular, vertical: true, fadeOut: true));
        SetEdge(_leftHighlight, showBevel, edge, CreateEdgeBrush(palette.Specular, vertical: false, fadeOut: true));
        SetEdge(_bottomShadow, showBevel, edge, CreateEdgeBrush(palette.Shadow, vertical: true, fadeOut: false));
        SetEdge(_rightShadow, showBevel, edge, CreateEdgeBrush(palette.Shadow, vertical: false, fadeOut: false));

        _innerWell.SetResourceReference(Border.BackgroundProperty, "WindowBackgroundBrush");
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _chassis = GetTemplateChild("PART_Chassis") as Border;
        _innerWell = GetTemplateChild("PART_InnerWell") as Border;
        _innerHighlight = GetTemplateChild("PART_InnerHighlight") as Border;
        _topHighlight = GetTemplateChild("PART_TopHighlight") as Border;
        _leftHighlight = GetTemplateChild("PART_LeftHighlight") as Border;
        _bottomShadow = GetTemplateChild("PART_BottomShadow") as Border;
        _rightShadow = GetTemplateChild("PART_RightShadow") as Border;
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

    private void HostWindow_Changed(object? sender, EventArgs e) => RefreshChrome();

    private void SkinState_PropertyChanged(object? sender, PropertyChangedEventArgs e) => RefreshChrome();

    private void AppearanceService_AppearanceChanged(object? sender, EventArgs e)
    {
        _effectiveBackdrop = WindowBackdropService.LastEffectiveMode;
        RefreshChrome();
    }

    private static void SetEdge(Border? edge, bool visible, double size, Brush brush)
    {
        if (edge is null)
        {
            return;
        }

        edge.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        edge.IsHitTestVisible = false;
        edge.Background = brush;
        if (edge.VerticalAlignment == VerticalAlignment.Top || edge.VerticalAlignment == VerticalAlignment.Bottom)
        {
            edge.Height = size;
        }
        else
        {
            edge.Width = size;
        }
    }

    private static Brush CreateChassisBrush(WindowBevelPalette palette, bool showBevel)
    {
        if (!showBevel)
        {
            return ResourceBrush("WindowBackgroundBrush");
        }

        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1)
        };
        brush.GradientStops.Add(new GradientStop(Parse(palette.Specular), 0));
        brush.GradientStops.Add(new GradientStop(Parse(palette.Face), 0.42));
        brush.GradientStops.Add(new GradientStop(Parse(palette.Face), 0.62));
        brush.GradientStops.Add(new GradientStop(Parse(palette.Shadow), 1));
        brush.Freeze();
        return brush;
    }

    private static Brush CreateEdgeBrush(string color, bool vertical, bool fadeOut)
    {
        var solid = Parse(color);
        var fade = Color.FromArgb(0, solid.R, solid.G, solid.B);
        var brush = new LinearGradientBrush
        {
            StartPoint = vertical ? new Point(0, 0) : new Point(0, 0),
            EndPoint = vertical ? new Point(0, 1) : new Point(1, 0)
        };
        if (fadeOut)
        {
            brush.GradientStops.Add(new GradientStop(solid, 0));
            brush.GradientStops.Add(new GradientStop(fade, 1));
        }
        else
        {
            brush.GradientStops.Add(new GradientStop(fade, 0));
            brush.GradientStops.Add(new GradientStop(solid, 1));
        }

        brush.Freeze();
        return brush;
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
