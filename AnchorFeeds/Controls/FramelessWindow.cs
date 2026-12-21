using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Shell;
using AnchorFeeds.Services;
using ShellChrome = System.Windows.Shell.WindowChrome;

namespace AnchorFeeds.Controls;

public static class FramelessWindow
{
    private const int WmGetMinMaxInfo = 0x0024;
    private const int WmSysCommand = 0x0112;
    private const int ScKeyMenu = 0xF100;
    private const uint MonitorDefaultToNearest = 2;
    private static readonly HashSet<Window> AttachedWindows = [];
    private static readonly HashSet<Window> CompactBevelWindows = [];

    static FramelessWindow()
    {
        AppearanceService.AppearanceChanged += (_, _) =>
        {
            foreach (var window in AttachedWindows.ToList())
            {
                ApplyChromeMetrics(window);
                ApplyMaximizedPadding(window);
                WindowBackdropService.Apply(window);
            }
        };
    }

    public static void Attach(Window window, WindowChrome? chrome = null, bool compactBevel = false)
    {
        if (compactBevel)
        {
            CompactBevelWindows.Add(window);
        }

        if (!AttachedWindows.Add(window))
        {
            ApplyChromeMetrics(window);
            return;
        }

        window.WindowStyle = WindowStyle.None;
        window.SnapsToDevicePixels = true;
        window.UseLayoutRounding = true;
        ApplyChromeMetrics(window);

        window.SourceInitialized += (_, _) =>
        {
            var source = HwndSource.FromHwnd(new WindowInteropHelper(window).Handle);
            source?.AddHook(WindowHook);
            WindowBackdropService.Apply(window);
        };
        window.StateChanged += (_, _) =>
        {
            ApplyMaximizedPadding(window);
            ApplyChromeMetrics(window);
        };
        window.Closed += (_, _) =>
        {
            AttachedWindows.Remove(window);
            CompactBevelWindows.Remove(window);
        };
        window.PreviewKeyDown += Window_PreviewKeyDown;
        ApplyMaximizedPadding(window);

        if (chrome is not null)
        {
            chrome.CloseButtonRightClicked += (_, _) =>
            {
                if (window is MainWindow mainWindow)
                {
                    mainWindow.ExitFromChromeClose();
                }
                else
                {
                    window.Close();
                }
            };
        }
    }

    public static void ApplyChromeMetrics(Window window)
    {
        var captionHeight = 36d;
        if (Application.Current?.Resources["TitleBarHeight"] is double height)
        {
            captionHeight = height;
        }

        var bevelWidth = 0d;
        if (Application.Current?.Resources["WindowBevelWidth"] is double skinBevel)
        {
            var sourceWidth = CompactBevelWindows.Contains(window)
                ? WindowBevelComposition.DialogWidth(skinBevel)
                : skinBevel;
            bevelWidth = WindowBevelComposition.EffectiveWidth(
                sourceWidth,
                window.WindowState == WindowState.Maximized);
        }

        captionHeight += bevelWidth;
        if (window.WindowState == WindowState.Maximized && window.Content is FrameworkElement root)
        {
            captionHeight += root.Margin.Top;
        }

        var resize = window.ResizeMode is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip
            ? new Thickness(6)
            : new Thickness(0);

        var glassFrame = WindowBackdropPolicy.UsesSystemBackdrop(WindowBackdropService.LastEffectiveMode)
            ? new Thickness(-1)
            : new Thickness(0);

        ShellChrome.SetWindowChrome(window, new ShellChrome
        {
            CaptionHeight = captionHeight,
            ResizeBorderThickness = resize,
            GlassFrameThickness = glassFrame,
            CornerRadius = Application.Current?.Resources["WindowCornerRadius"] as CornerRadius? ?? new CornerRadius(0),
            UseAeroCaptionButtons = false,
            NonClientFrameEdges = NonClientFrameEdges.None
        });
    }

    private static void ApplyMaximizedPadding(Window window)
    {
        if (window.Content is not FrameworkElement root)
        {
            return;
        }

        if (window.WindowState == WindowState.Maximized)
        {
            var border = SystemParameters.WindowResizeBorderThickness;
            root.Margin = new Thickness(
                Math.Max(border.Left, 7),
                Math.Max(border.Top, 7),
                Math.Max(border.Right, 7),
                Math.Max(border.Bottom, 7));
        }
        else
        {
            root.Margin = new Thickness(0);
        }
    }

    private static void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (sender is Window window &&
            e.SystemKey == System.Windows.Input.Key.Space &&
            (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Alt) == System.Windows.Input.ModifierKeys.Alt)
        {
            var point = window.PointToScreen(new System.Windows.Point(0, 0));
            SystemCommands.ShowSystemMenu(window, point);
            e.Handled = true;
        }
    }

    private static IntPtr WindowHook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == WmGetMinMaxInfo)
        {
            UpdateMinMaxInfo(hwnd, lParam);
        }
        else if (message == WmSysCommand && (wParam.ToInt32() & 0xFFF0) == ScKeyMenu)
        {
            // Keep Alt+Space available for the system menu.
        }

        return IntPtr.Zero;
    }

    private static void UpdateMinMaxInfo(IntPtr hwnd, IntPtr lParam)
    {
        var monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
        if (monitor == IntPtr.Zero)
        {
            return;
        }

        var monitorInfo = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfo(monitor, ref monitorInfo))
        {
            return;
        }

        var info = Marshal.PtrToStructure<MinMaxInfo>(lParam);
        var work = monitorInfo.Work;
        var display = monitorInfo.Monitor;
        info.MaxPosition.X = Math.Abs(work.Left - display.Left);
        info.MaxPosition.Y = Math.Abs(work.Top - display.Top);
        info.MaxSize.X = Math.Abs(work.Right - work.Left);
        info.MaxSize.Y = Math.Abs(work.Bottom - work.Top);
        Marshal.StructureToPtr(info, lParam, true);
    }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MonitorInfo lpmi);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo
    {
        public NativePoint Reserved;
        public NativePoint MaxSize;
        public NativePoint MaxPosition;
        public NativePoint MinTrackSize;
        public NativePoint MaxTrackSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public Rect Monitor;
        public Rect Work;
        public int Flags;
    }
}
