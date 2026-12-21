using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using AnchorFeeds.Controls;
using AnchorFeeds.Services;

namespace AnchorFeeds;

public sealed class ThemedDialogButton
{
    public required string Label { get; init; }
    public MessageBoxResult Result { get; init; } = MessageBoxResult.None;
    public string? ChoiceId { get; init; }
    public bool IsDefault { get; init; }
    public bool IsCancel { get; init; }
}

public partial class ThemedMessageDialog : Window
{
    private readonly MessageBoxButton _buttons;
    private readonly IReadOnlyList<ThemedDialogButton> _dialogButtons;
    private bool _completed;

    public ThemedMessageDialog(
        string message,
        string caption,
        MessageBoxButton buttons,
        MessageBoxImage image,
        IReadOnlyList<ThemedDialogButton>? customButtons = null)
    {
        InitializeComponent();
        FramelessWindow.Attach(this, TitleBarChrome, compactBevel: true);

        Title = string.IsNullOrWhiteSpace(caption) ? "AnchorFeeds" : caption;
        MessageText.Text = message ?? string.Empty;
        LocalizationService.Apply(this);
        _buttons = buttons;
        _dialogButtons = customButtons is { Count: > 0 }
            ? customButtons
            : AppMessageDialog.ButtonsFor(buttons);
        Result = AppMessageDialog.CloseResult(buttons, customButtons);
        ChoiceId = customButtons?.FirstOrDefault(button => button.IsCancel)?.ChoiceId
            ?? customButtons?.LastOrDefault()?.ChoiceId;

        ApplySeverity(image);
        CopyButton.Visibility = image is MessageBoxImage.Error or MessageBoxImage.Warning
            ? Visibility.Visible
            : Visibility.Collapsed;
        BuildButtons();
        ApplyDialogSizeLimits();
        Loaded += (_, _) => FocusDefaultButton();
    }

    public MessageBoxResult Result { get; private set; }

    public string? ChoiceId { get; private set; }

    private void ApplySeverity(MessageBoxImage image)
    {
        var (glyph, brushKey) = image switch
        {
            MessageBoxImage.Error => ("✕", "DangerBrush"),
            MessageBoxImage.Warning => ("!", "LiveIndicatorBrush"),
            MessageBoxImage.Question => ("?", "AccentBrush"),
            MessageBoxImage.Information => ("i", "AccentBrush"),
            _ => (string.Empty, "AccentBrush")
        };

        if (string.IsNullOrEmpty(glyph))
        {
            SeverityBadge.Visibility = Visibility.Collapsed;
            return;
        }

        SeverityGlyph.Text = glyph;
        SeverityBadge.SetResourceReference(Border.BorderBrushProperty, brushKey);
        SeverityBadge.SetResourceReference(Border.BackgroundProperty, "ElevatedBackgroundBrush");
        SeverityGlyph.SetResourceReference(TextBlock.ForegroundProperty, brushKey);
    }

    private void BuildButtons()
    {
        ButtonPanel.Children.Clear();
        foreach (var spec in _dialogButtons)
        {
            var button = new Button
            {
                Content = spec.Label,
                Padding = new Thickness(16, 6, 16, 6),
                MinWidth = 84,
                Margin = new Thickness(8, 0, 0, 0),
                IsDefault = spec.IsDefault,
                Tag = spec
            };
            if (spec.IsDefault)
            {
                button.SetResourceReference(BackgroundProperty, "AccentBrush");
                button.SetResourceReference(ForegroundProperty, "AccentTextBrush");
                button.SetResourceReference(BorderBrushProperty, "AccentBrush");
            }

            button.Click += DialogButton_Click;
            ButtonPanel.Children.Add(button);
        }
    }

    private void ApplyDialogSizeLimits()
    {
        var workArea = SystemParameters.WorkArea;
        var preferredMaxWidth = _dialogButtons.Count > 3 ? 760 : 640;
        MaxWidth = Math.Min(preferredMaxWidth, Math.Max(420, workArea.Width * 0.56));
        MaxHeight = Math.Max(280, workArea.Height * 0.72);
        var scroll = FindVisualParent<ScrollViewer>(MessageText);
        if (scroll is not null)
        {
            scroll.MaxHeight = Math.Max(120, MaxHeight - 180);
        }
    }

    private void FocusDefaultButton()
    {
        var defaultButton = ButtonPanel.Children.OfType<Button>().FirstOrDefault(button => button.IsDefault)
            ?? ButtonPanel.Children.OfType<Button>().FirstOrDefault();
        defaultButton?.Focus();
    }

    private void DialogButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: ThemedDialogButton spec })
        {
            Complete(spec.Result, spec.ChoiceId);
        }
    }

    private void Window_PreviewKeyDown_Escape(KeyEventArgs e)
    {
        if (e.Key != Key.Escape)
        {
            return;
        }

        var cancel = _dialogButtons.FirstOrDefault(button => button.IsCancel) ?? _dialogButtons[^1];
        Complete(cancel.Result, cancel.ChoiceId);
        e.Handled = true;
    }

    private void CopyButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(MessageText.Text ?? string.Empty);
            CopyButton.Content = "Copied";
        }
        catch (Exception)
        {
            CopyButton.Content = "Copy failed";
        }
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Window_PreviewKeyDown_Escape(e);
            return;
        }

        if (e.Key == Key.C && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            if (string.IsNullOrEmpty(MessageText.SelectedText))
            {
                CopyButton_Click(CopyButton, new RoutedEventArgs());
                e.Handled = CopyButton.Visibility == Visibility.Visible;
            }
        }
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (!_completed)
        {
            Result = AppMessageDialog.CloseResult(_buttons, _dialogButtons);
            ChoiceId = _dialogButtons.FirstOrDefault(button => button.IsCancel)?.ChoiceId
                ?? _dialogButtons.LastOrDefault()?.ChoiceId;
            _completed = true;
        }

        base.OnClosing(e);
    }

    private void Complete(MessageBoxResult result, string? choiceId)
    {
        if (_completed)
        {
            return;
        }

        Result = result;
        ChoiceId = choiceId;
        _completed = true;
        try
        {
            DialogResult = result is MessageBoxResult.OK or MessageBoxResult.Yes;
        }
        catch (InvalidOperationException)
        {
            Close();
        }
    }

    private static T? FindVisualParent<T>(DependencyObject? child) where T : DependencyObject
    {
        while (child is not null)
        {
            if (child is T match)
            {
                return match;
            }

            child = VisualTreeHelper.GetParent(child);
        }

        return null;
    }
}
