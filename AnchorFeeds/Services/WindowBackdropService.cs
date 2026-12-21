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
    private const int DwmwaSystemBackdropType = 38;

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
        ApplyWindowSurface(window, effective);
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
            if (window.Content is Border chrome)
            {
                chrome.Background = Brushes.Transparent;
            }

            return;
        }

        window.SetResourceReference(Control.BackgroundProperty, "WindowBackgroundBrush");
        if (window.Content is Border root)
        {
            root.SetResourceReference(Border.BackgroundProperty, "WindowBackgroundBrush");
        }
    }

    private static bool IsDarkTheme()
    {
        if (Application.Current?.Resources["WindowBackgroundBrush"] is SolidColorBrush brush)
        {
            return ColorMath.RelativeLuminance(new ColorMath.Rgba(brush.Color.A, brush.Color.R, brush.Color.G, brush.Color.B)) < 0.45;
        }

        return false;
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
