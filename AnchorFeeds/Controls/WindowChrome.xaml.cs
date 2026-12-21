using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;

namespace AnchorFeeds.Controls;

public partial class WindowChrome : UserControl
{
    public static readonly DependencyProperty TitleBarContentProperty =
        DependencyProperty.Register(
            nameof(TitleBarContent),
            typeof(object),
            typeof(WindowChrome),
            new PropertyMetadata(null, OnTitleBarContentChanged));

    private Window? _hostWindow;
    private DependencyPropertyDescriptor? _titleDescriptor;

    public WindowChrome()
    {
        InitializeComponent();
        Loaded += WindowChrome_Loaded;
        Unloaded += WindowChrome_Unloaded;
    }

    public object? TitleBarContent
    {
        get => GetValue(TitleBarContentProperty);
        set => SetValue(TitleBarContentProperty, value);
    }

    public event EventHandler? CloseButtonRightClicked;

    private static void OnTitleBarContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is WindowChrome chrome)
        {
            chrome.TitleBarActions.Content = e.NewValue;
        }
    }

    private void WindowChrome_Loaded(object sender, RoutedEventArgs e)
    {
        _hostWindow = Window.GetWindow(this);
        if (_hostWindow is not { } window)
        {
            return;
        }

        window.Activated += HostWindow_ActivationChanged;
        window.Deactivated += HostWindow_ActivationChanged;
        window.StateChanged += HostWindow_StateChanged;
        _titleDescriptor = DependencyPropertyDescriptor.FromProperty(Window.TitleProperty, typeof(Window));
        _titleDescriptor?.AddValueChanged(window, HostWindow_TitleChanged);
        UpdateTitle(window);
        UpdateIcon(window);
        UpdateMaximizeState(window);
        UpdateActiveState(window);
        UpdateCaptionButtons(window);
    }

    private void WindowChrome_Unloaded(object sender, RoutedEventArgs e)
    {
        if (_hostWindow is not { } window)
        {
            return;
        }

        window.Activated -= HostWindow_ActivationChanged;
        window.Deactivated -= HostWindow_ActivationChanged;
        window.StateChanged -= HostWindow_StateChanged;
        _titleDescriptor?.RemoveValueChanged(window, HostWindow_TitleChanged);
        _hostWindow = null;
    }

    private void HostWindow_TitleChanged(object? sender, EventArgs e)
    {
        if (_hostWindow is { } window)
        {
            UpdateTitle(window);
        }
    }

    private void HostWindow_StateChanged(object? sender, EventArgs e)
    {
        if (_hostWindow is { } window)
        {
            UpdateMaximizeState(window);
        }
    }

    private void HostWindow_ActivationChanged(object? sender, EventArgs e)
    {
        if (_hostWindow is { } window)
        {
            UpdateActiveState(window);
        }
    }

    private void UpdateTitle(Window window) => TitleText.Text = window.Title;

    private void UpdateIcon(Window window)
    {
        if (window.Icon is not null)
        {
            IconImage.Source = window.Icon;
            IconImage.Visibility = Visibility.Visible;
            return;
        }

        try
        {
            IconImage.Source = new BitmapImage(new Uri("pack://application:,,,/Assets/AnchorFeeds.ico"));
            IconImage.Visibility = Visibility.Visible;
        }
        catch (Exception)
        {
            IconImage.Visibility = Visibility.Collapsed;
        }
    }

    private void UpdateMaximizeState(Window window)
    {
        var maximized = window.WindowState == WindowState.Maximized;
        MaximizeButton.ToolTip = maximized ? "Restore" : "Maximize";
        MaximizeGlyph.Data = Geometry.Parse(maximized
            ? "M 2,0.5 H 9.5 V 8 H 8 V 2 H 2 Z M 0.5,2 H 8 V 9.5 H 0.5 Z"
            : "M 0.5,0.5 H 9.5 V 9.5 H 0.5 Z");
    }

    private void UpdateActiveState(Window window)
    {
        var active = window.IsActive;
        TitleText.SetResourceReference(
            TextBlock.ForegroundProperty,
            active ? "TitleBarForegroundBrush" : "TitleBarInactiveForegroundBrush");
        TitleBarBorder.Opacity = active ? 1 : 0.92;
    }

    private void UpdateCaptionButtons(Window window)
    {
        MinimizeButton.Visibility = window.ResizeMode is ResizeMode.CanMinimize or ResizeMode.CanResize or ResizeMode.CanResizeWithGrip
            ? Visibility.Visible
            : Visibility.Collapsed;
        MaximizeButton.Visibility = window.ResizeMode is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void TitleBarBorder_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_hostWindow is not { } window)
        {
            return;
        }

        if (e.ClickCount == 2 && MaximizeButton.Visibility == Visibility.Visible)
        {
            ToggleMaximize(window);
            e.Handled = true;
            return;
        }

        if (e.ChangedButton == MouseButton.Left)
        {
            try
            {
                window.DragMove();
            }
            catch (InvalidOperationException)
            {
                // DragMove throws if the mouse button is released before the call.
            }
        }
    }

    private void TitleBarBorder_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        ShowSystemMenu();
        e.Handled = true;
    }

    private void IconImage_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2 && _hostWindow is { } window)
        {
            window.Close();
            e.Handled = true;
            return;
        }

        ShowSystemMenu();
        e.Handled = true;
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        if (_hostWindow is { } window)
        {
            SystemCommands.MinimizeWindow(window);
        }
    }

    private void MaximizeButton_Click(object sender, RoutedEventArgs e)
    {
        if (_hostWindow is { } window)
        {
            ToggleMaximize(window);
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => _hostWindow?.Close();

    private void CloseButton_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        CloseButtonRightClicked?.Invoke(this, EventArgs.Empty);
        e.Handled = true;
    }

    private void ShowSystemMenu()
    {
        if (_hostWindow is not { } window)
        {
            return;
        }

        var point = PointToScreen(new Point(0, ActualHeight));
        SystemCommands.ShowSystemMenu(window, point);
    }

    private static void ToggleMaximize(Window window) =>
        window.WindowState = window.WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
}
