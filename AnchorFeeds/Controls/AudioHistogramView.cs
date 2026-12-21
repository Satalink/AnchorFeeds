using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using AnchorFeeds.Models;
using AnchorFeeds.Services;
using Color = System.Windows.Media.Color;

namespace AnchorFeeds.Controls;

/// <summary>
/// Compact live bar graph driven by the current article playback audio.
/// </summary>
public sealed class AudioHistogramView : FrameworkElement
{
    private readonly float[] _target = new float[AudioSpectrum.DefaultBandCount];
    private readonly float[] _display = new float[AudioSpectrum.DefaultBandCount];
    private readonly float[] _samples = new float[AudioSpectrum.DefaultFftSize];
    private readonly DispatcherTimer _timer;
    private AudioPlaybackTap? _tap;
    private bool _enabled;
    private bool _playing;
    private bool _muted;
    private double _volume = 1;
    private string? _sourcePath;
    private TimeSpan _position;

    public AudioHistogramView()
    {
        SetHistogramHeight(AppSettings.DefaultAudioHistogramHeight);
        SnapsToDevicePixels = true;
        UseLayoutRounding = true;
        IsHitTestVisible = false;
        AudioSpectrum.FillBaseline(_display);
        AudioSpectrum.FillBaseline(_target);
        _timer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(33)
        };
        _timer.Tick += (_, _) => Tick();
        Loaded += (_, _) => UpdateRunningState();
        Unloaded += (_, _) => StopCapture();
        IsVisibleChanged += (_, _) => UpdateRunningState();
        AppearanceService.AppearanceChanged += OnAppearanceChanged;
    }

    public void SetHistogramHeight(double height)
    {
        var clamped = AppSettings.ClampAudioHistogramHeight(height);
        Height = clamped;
        MinHeight = clamped;
        MaxHeight = clamped;
        InvalidateVisual();
    }

    public void SetEnabled(bool enabled)
    {
        if (_enabled == enabled)
        {
            Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
            return;
        }

        _enabled = enabled;
        Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
        if (!enabled)
        {
            StopCapture();
            AudioSpectrum.FillBaseline(_display);
        }

        UpdateRunningState();
        InvalidateVisual();
    }

    public void UpdatePlayback(string? sourcePath, TimeSpan position, bool playing, bool muted, double volume)
    {
        _sourcePath = sourcePath;
        _position = position;
        _playing = playing;
        _muted = muted;
        _volume = volume;
        _tap?.SetPlayback(sourcePath, position, playing, muted, volume);
        UpdateRunningState();
    }

    public void Shutdown()
    {
        AppearanceService.AppearanceChanged -= OnAppearanceChanged;
        StopCapture();
        _tap?.Dispose();
        _tap = null;
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        var width = ActualWidth;
        var height = ActualHeight;
        if (width <= 1 || height <= 1)
        {
            return;
        }

        var palette = HistogramPalette.Current();
        var radius = Math.Min(palette.ContainerRadius, height / 2);
        drawingContext.DrawRoundedRectangle(
            palette.ContainerBrush,
            palette.ContainerPen,
            new Rect(0.5, 0.5, Math.Max(0, width - 1), Math.Max(0, height - 1)),
            radius,
            radius);

        const double gap = 2;
        var inset = VerticalInsetFor(height);
        var usableWidth = Math.Max(0, width - inset * 2);
        var usableHeight = Math.Max(0, height - inset * 2);
        var barWidth = Math.Max(1.5, (usableWidth - gap * (_display.Length - 1)) / _display.Length);
        var baselineHeight = Math.Max(BaselineMinFor(height), usableHeight * AudioSpectrum.QuietBaseline);

        for (var i = 0; i < _display.Length; i++)
        {
            var level = Math.Clamp(_display[i], AudioSpectrum.QuietBaseline, 1f);
            var barHeight = Math.Max(baselineHeight, usableHeight * level);
            var x = inset + i * (barWidth + gap);
            var y = height - inset - barHeight;
            var brush = level <= AudioSpectrum.QuietBaseline + 0.01f
                ? palette.BaselineBrush
                : palette.BarBrushFor(level);
            var cap = Math.Min(palette.BarRadius, barWidth / 2);
            drawingContext.DrawRoundedRectangle(
                brush,
                null,
                new Rect(x, y, barWidth, barHeight),
                cap,
                cap);
        }
    }

    private static double VerticalInsetFor(double height)
    {
        var scale = height / AppSettings.DefaultAudioHistogramHeight;
        return Math.Clamp(4.5 * scale, 3, 8);
    }

    private static double BaselineMinFor(double height)
    {
        var scale = height / AppSettings.DefaultAudioHistogramHeight;
        return Math.Max(1.5, 2.4 * scale);
    }

    private void Tick()
    {
        if (!_enabled || !IsVisible)
        {
            StopTimer();
            return;
        }

        var live = _playing && !_muted && _volume > 0;
        if (live && _tap is not null)
        {
            if (_tap.TryCopySamples(_samples, out var sampleRate) && sampleRate > 0)
            {
                AudioSpectrum.Analyze(_samples, sampleRate, _target);
            }
            else
            {
                AudioSpectrum.AnalyzePeak(_tap.ReadPeak(), _target);
            }
        }
        else
        {
            AudioSpectrum.FillBaseline(_target);
        }

        AudioSpectrum.Smooth(_display, _target);
        InvalidateVisual();

        if (!live && AudioSpectrum.IsSettled(_display))
        {
            StopCapture();
        }
    }

    private void UpdateRunningState()
    {
        if (!_enabled || !IsVisible || !IsLoaded)
        {
            StopCapture();
            return;
        }

        var window = Window.GetWindow(this);
        if (window is { IsVisible: false } || window?.WindowState == WindowState.Minimized)
        {
            StopCapture();
            return;
        }

        var live = _playing && !_muted && _volume > 0;
        if (live)
        {
            StartCapture();
            StartTimer();
            return;
        }

        if (!AudioSpectrum.IsSettled(_display))
        {
            StartTimer();
            return;
        }

        StopCapture();
    }

    private void StartCapture()
    {
        _tap ??= new AudioPlaybackTap();
        _tap.SetPlayback(_sourcePath, _position, _playing, _muted, _volume);
        _tap.Start();
    }

    private void StopCapture()
    {
        StopTimer();
        _tap?.Stop();
    }

    private void StartTimer()
    {
        if (!_timer.IsEnabled)
        {
            _timer.Start();
        }
    }

    private void StopTimer()
    {
        if (_timer.IsEnabled)
        {
            _timer.Stop();
        }
    }

    private void OnAppearanceChanged(object? sender, EventArgs e) => InvalidateVisual();

    private readonly record struct HistogramPalette(
        Brush ContainerBrush,
        Pen? ContainerPen,
        Brush BaselineBrush,
        Brush BarBrush,
        Brush PeakBrush,
        double ContainerRadius,
        double BarRadius)
    {
        public Brush BarBrushFor(float level) =>
            level >= 0.82f ? PeakBrush : BarBrush;

        public static HistogramPalette Current()
        {
            var style = SkinState.Current.PlayerBarStyle;
            var accent = ResourceBrush("AccentBrush", Color.FromRgb(37, 99, 166));
            var muted = ResourceBrush("TextMutedBrush", Color.FromRgb(96, 107, 120));
            var live = ResourceBrush("LiveIndicatorBrush", Color.FromRgb(209, 52, 56));
            var surface = ResourceBrush("ElevatedBackgroundBrush", Color.FromRgb(248, 249, 250));
            var border = ResourceBrush("BorderBrush", Color.FromRgb(226, 229, 233));

            return style switch
            {
                "broadcast" => new HistogramPalette(
                    WithOpacity(surface, 0.92),
                    new Pen(border, 1),
                    WithOpacity(muted, 0.45),
                    Freeze(Color.FromRgb(232, 163, 23)),
                    live,
                    3,
                    1),
                "glass" => new HistogramPalette(
                    WithOpacity(surface, 0.38),
                    new Pen(WithOpacity(border, 0.55), 1),
                    WithOpacity(muted, 0.35),
                    WithOpacity(accent, 0.92),
                    accent,
                    10,
                    2),
                "editorial" => new HistogramPalette(
                    Brushes.Transparent,
                    new Pen(WithOpacity(border, 0.7), 1),
                    WithOpacity(muted, 0.4),
                    Freeze(Color.FromRgb(184, 115, 51)),
                    Freeze(Color.FromRgb(166, 84, 36)),
                    0,
                    0.5),
                _ => new HistogramPalette(
                    WithOpacity(surface, 0.7),
                    new Pen(WithOpacity(border, 0.8), 1),
                    WithOpacity(muted, 0.4),
                    accent,
                    accent,
                    2,
                    1.5)
            };
        }

        private static Brush ResourceBrush(string key, Color fallback)
        {
            if (Application.Current?.Resources[key] is SolidColorBrush brush)
            {
                return brush;
            }

            return Freeze(fallback);
        }

        private static Brush WithOpacity(Brush brush, double opacity)
        {
            if (brush is SolidColorBrush solid)
            {
                var color = solid.Color;
                return Freeze(Color.FromArgb((byte)Math.Clamp(opacity * 255, 0, 255), color.R, color.G, color.B));
            }

            return brush;
        }

        private static SolidColorBrush Freeze(Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }
    }
}
