using System.Windows;
using AnchorFeeds.Services;
using Application = System.Windows.Application;

namespace AnchorFeeds;

/// <summary>
/// Shows alert, confirmation, and error prompts with the active Skin and Theme.
/// Falls back to the native MessageBox only before appearance initialization
/// or if the themed dialog cannot be constructed.
/// </summary>
public static class AppMessageDialog
{
    public static MessageBoxResult Show(string messageBoxText) =>
        Show(null, messageBoxText, "AnchorFeeds", MessageBoxButton.OK, MessageBoxImage.None);

    public static MessageBoxResult Show(string messageBoxText, string caption) =>
        Show(null, messageBoxText, caption, MessageBoxButton.OK, MessageBoxImage.None);

    public static MessageBoxResult Show(string messageBoxText, string caption, MessageBoxButton button) =>
        Show(null, messageBoxText, caption, button, MessageBoxImage.None);

    public static MessageBoxResult Show(
        string messageBoxText,
        string caption,
        MessageBoxButton button,
        MessageBoxImage icon) =>
        Show(null, messageBoxText, caption, button, icon);

    public static MessageBoxResult Show(
        Window? owner,
        string messageBoxText,
        string caption,
        MessageBoxButton button,
        MessageBoxImage icon) =>
        ShowCore(owner, messageBoxText, caption, button, icon, customButtons: null).Result;

    public static string ShowChoices(
        Window? owner,
        string messageBoxText,
        string caption,
        MessageBoxImage icon,
        IReadOnlyList<ThemedDialogButton> choices)
    {
        if (choices.Count == 0)
        {
            throw new ArgumentException("At least one choice is required.", nameof(choices));
        }

        var outcome = ShowCore(
            owner,
            messageBoxText,
            caption,
            MessageBoxButton.OK,
            icon,
            choices);
        return outcome.ChoiceId
            ?? choices.FirstOrDefault(choice => choice.IsCancel)?.ChoiceId
            ?? choices[^1].ChoiceId
            ?? string.Empty;
    }

    internal static bool CanUseThemedDialog()
    {
        if (Application.Current is null || !AppearanceService.IsInitialized)
        {
            return false;
        }

        return Application.Current.Resources.Contains("WindowBackgroundBrush") &&
               Application.Current.Resources.Contains("TextPrimaryBrush");
    }

    internal static IReadOnlyList<ThemedDialogButton> ButtonsFor(MessageBoxButton buttons) =>
        buttons switch
        {
            MessageBoxButton.OKCancel =>
            [
                new ThemedDialogButton { Label = "OK", Result = MessageBoxResult.OK, IsDefault = true },
                new ThemedDialogButton { Label = "Cancel", Result = MessageBoxResult.Cancel, IsCancel = true }
            ],
            MessageBoxButton.YesNo =>
            [
                new ThemedDialogButton { Label = "Yes", Result = MessageBoxResult.Yes, IsDefault = true },
                new ThemedDialogButton { Label = "No", Result = MessageBoxResult.No, IsCancel = true }
            ],
            MessageBoxButton.YesNoCancel =>
            [
                new ThemedDialogButton { Label = "Yes", Result = MessageBoxResult.Yes, IsDefault = true },
                new ThemedDialogButton { Label = "No", Result = MessageBoxResult.No },
                new ThemedDialogButton { Label = "Cancel", Result = MessageBoxResult.Cancel, IsCancel = true }
            ],
            _ =>
            [
                new ThemedDialogButton
                {
                    Label = "OK",
                    Result = MessageBoxResult.OK,
                    IsDefault = true,
                    IsCancel = true
                }
            ]
        };

    internal static MessageBoxResult CloseResult(
        MessageBoxButton buttons,
        IReadOnlyList<ThemedDialogButton>? customButtons = null)
    {
        if (customButtons is { Count: > 0 })
        {
            return customButtons.FirstOrDefault(button => button.IsCancel)?.Result
                ?? customButtons[^1].Result;
        }

        return buttons switch
        {
            MessageBoxButton.OKCancel => MessageBoxResult.Cancel,
            MessageBoxButton.YesNo => MessageBoxResult.No,
            MessageBoxButton.YesNoCancel => MessageBoxResult.Cancel,
            _ => MessageBoxResult.OK
        };
    }

    private static (MessageBoxResult Result, string? ChoiceId) ShowCore(
        Window? owner,
        string messageBoxText,
        string caption,
        MessageBoxButton button,
        MessageBoxImage icon,
        IReadOnlyList<ThemedDialogButton>? customButtons)
    {
        messageBoxText ??= string.Empty;
        caption ??= string.Empty;

        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            return dispatcher.Invoke(() => ShowCore(owner, messageBoxText, caption, button, icon, customButtons));
        }

        if (!CanUseThemedDialog())
        {
            return (ShowNative(owner, messageBoxText, caption, button, icon, customButtons), FallbackChoiceId(customButtons));
        }

        try
        {
            var dialog = new ThemedMessageDialog(messageBoxText, caption, button, icon, customButtons);
            AssignOwner(dialog, owner);
            dialog.ShowDialog();
            return (dialog.Result, dialog.ChoiceId);
        }
        catch (Exception ex)
        {
            DiagnosticLog.Exception("Themed message dialog failed", ex);
            return (ShowNative(owner, messageBoxText, caption, button, icon, customButtons), FallbackChoiceId(customButtons));
        }
    }

    private static void AssignOwner(Window dialog, Window? owner)
    {
        var resolvedOwner = ResolveOwner(owner);
        if (resolvedOwner is not null)
        {
            dialog.Owner = resolvedOwner;
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            return;
        }

        dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
    }

    private static Window? ResolveOwner(Window? owner)
    {
        if (owner is { IsVisible: true })
        {
            return owner;
        }

        if (Application.Current?.MainWindow is { IsVisible: true } mainWindow)
        {
            return mainWindow;
        }

        return Application.Current?.Windows.OfType<Window>().FirstOrDefault(window => window.IsVisible);
    }

    private static MessageBoxResult ShowNative(
        Window? owner,
        string messageBoxText,
        string caption,
        MessageBoxButton button,
        MessageBoxImage icon,
        IReadOnlyList<ThemedDialogButton>? customButtons)
    {
        if (customButtons is { Count: > 0 })
        {
            if (owner is null)
            {
                MessageBox.Show(messageBoxText, caption, MessageBoxButton.OK, icon);
            }
            else
            {
                MessageBox.Show(owner, messageBoxText, caption, MessageBoxButton.OK, icon);
            }

            return CloseResult(button, customButtons);
        }

        return owner is null
            ? MessageBox.Show(messageBoxText, caption, button, icon)
            : MessageBox.Show(owner, messageBoxText, caption, button, icon);
    }

    private static string? FallbackChoiceId(IReadOnlyList<ThemedDialogButton>? customButtons) =>
        customButtons?.FirstOrDefault(button => button.IsCancel)?.ChoiceId
        ?? customButtons?.LastOrDefault()?.ChoiceId;
}
