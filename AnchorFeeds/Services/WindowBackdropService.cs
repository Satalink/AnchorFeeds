using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using AnchorFeeds.Models;

namespace AnchorFeeds.Services;

public static class WindowBackdropService
{
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwaBorderColor = 34;
    private const int DwmwaSystemBackdropType = 38;
    private const int DwmwcpRound = 2;
    private const int DwmwcpDoNotRound = 1;

    public static string LastEffectiveMode { get; private set; } = "none";

    public static string Apply(Window window)
    {
        var requested = SkinService.CurrentDefinition.Tokens.BackdropCapability;
        var effective = WindowBackdropPolicy.Resolve(
            requested,
            WindowBackdropPolicy.ReadOsBuild(),
            WindowBackdropPolicy.IsDwmAvailable());

        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero)
        {
            LastEffectiveMode = effective;
            SkinState.Current.SetEffectiveBackdrop(effective);
            return effective;
        }

        if (WindowBackdropPolicy.UsesSystemBackdrop(effective))
        {
            if (!TryApplySystemBackdrop(window, hwnd, effective))
            {
                effective = "translucent";
                ResetSystemBackdrop(hwnd);
            }
        }
        else
        {
            ResetSystemBackdrop(hwnd);
        }

        LastEffectiveMode = effective;
        SkinState.Current.SetEffectiveBackdrop(effective);
        if (GlassMaterial.UsesGlass(SkinService.CurrentDefinition.Tokens))
        {
            SkinService.RefreshMaterial();
        }

        ApplyWindowSurface(window, effective);
        ApplyDwmChrome(hwnd, effective);
        Controls.FramelessWindow.ApplyChromeMetrics(window);
        return effective;
    }

    private static bool TryApplySystemBackdrop(Window window, IntPtr hwnd, string effective)
    {
        try
        {
            var dark = IsDarkTheme() ? 1 : 0;
            _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref dark, sizeof(int));

            var backdrop = (int)WindowBackdropPolicy.ToBackdropType(effective);
            var result = DwmSetWindowAttribute(hwnd, DwmwaSystemBackdropType, ref backdrop, sizeof(int));
            if (result != 0)
            {
                DiagnosticLog.Write("Skins", $"DWM backdrop '{effective}' was rejected ({result}). Using the translucent fallback.");
                return false;
            }

            var margins = new Margins { Left = -1, Right = -1, Top = -1, Bottom = -1 };
            _ = DwmExtendFrameIntoClientArea(hwnd, ref margins);

            if (HwndSource.FromHwnd(hwnd) is { CompositionTarget: { } target })
            {
                target.BackgroundColor = Colors.Transparent;
            }

            window.Background = Brushes.Transparent;
            window.SetValue(System.Windows.Shell.WindowChrome.GlassFrameThicknessProperty, new Thickness(-1));
            return true;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or InvalidOperationException)
        {
            DiagnosticLog.Write("Skins", $"DWM backdrop is unavailable: {ex.Message}");
            return false;
        }
    }

    private static void ResetSystemBackdrop(IntPtr hwnd)
    {
        try
        {
            var none = (int)WindowBackdropType.None;
            _ = DwmSetWindowAttribute(hwnd, DwmwaSystemBackdropType, ref none, sizeof(int));
            var margins = new Margins();
            _ = DwmExtendFrameIntoClientArea(hwnd, ref margins);
            if (HwndSource.FromHwnd(hwnd) is { CompositionTarget: { } target } &&
                Application.Current?.Resources["WindowBackgroundBrush"] is SolidColorBrush brush)
            {
                target.BackgroundColor = brush.Color;
            }

            if (HwndSource.FromHwnd(hwnd)?.RootVisual is Window resetWindow)
            {
                resetWindow.SetValue(System.Windows.Shell.WindowChrome.GlassFrameThicknessProperty, new Thickness(0));
            }
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            // Hosts without dwmapi keep the solid theme surface.
        }
    }

    private static void ApplyWindowSurface(Window window, string effective)
    {
        if (WindowBackdropPolicy.UsesSystemBackdrop(effective))
        {
            window.Background = Brushes.Transparent;
            ApplyRootSurface(window);
            return;
        }

        window.SetResourceReference(Control.BackgroundProperty, "WindowBackgroundBrush");
        ApplyRootSurface(window);
    }

    private static void ApplyRootSurface(Window window)
    {
        if (window.Content is Controls.WindowBevelFrame frame)
        {
            frame.ApplySurface(LastEffectiveMode);
            return;
        }

        if (window.Content is Border root)
        {
            root.SetResourceReference(Border.BackgroundProperty, "WindowBackgroundBrush");
        }
    }

    private static void ApplyDwmChrome(IntPtr hwnd, string effective)
    {
        try
        {
            var round = SkinService.CurrentDefinition.Tokens.WindowCornerRadius > 0 ? DwmwcpRound : DwmwcpDoNotRound;
            _ = DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref round, sizeof(int));

            if (Application.Current?.Resources["WindowBorderBrush"] is SolidColorBrush border)
            {
                var color = border.Color;
                var colorRef = color.R | (color.G << 8) | (color.B << 16);
                _ = DwmSetWindowAttribute(hwnd, DwmwaBorderColor, ref colorRef, sizeof(int));
            }

            if (WindowBackdropPolicy.UsesSystemBackdrop(effective) &&
                HwndSource.FromHwnd(hwnd)?.RootVisual is Window window &&
                System.Windows.Shell.WindowChrome.GetWindowChrome(window) is { } chrome)
            {
                chrome.GlassFrameThickness = new Thickness(-1);
            }
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or InvalidOperationException)
        {
            // Hosts without dwmapi keep the themed chrome.
        }
    }

    private static bool IsDarkTheme()
    {
        var window = ColorMath.Parse(ThemeService.CurrentPalette.WindowBackground);
        return ColorMath.RelativeLuminance(window) < 0.45;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int attributeValue, int attributeSize);

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);

    [StructLayout(LayoutKind.Sequential)]
    private struct Margins
    {
        public int Left;
        public int Right;
        public int Top;
        public int Bottom;
    }
}
