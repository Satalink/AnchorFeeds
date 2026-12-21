using System.Windows;
using AnchorFeeds;
using Xunit;

namespace AnchorFeeds.Tests;

public sealed class AppMessageDialogTests
{
    [Fact]
    public void ButtonsFor_SupportsStandardMessageBoxCombinations()
    {
        Assert.Equal(["OK"], Labels(MessageBoxButton.OK));
        Assert.Equal(["OK", "Cancel"], Labels(MessageBoxButton.OKCancel));
        Assert.Equal(["Yes", "No"], Labels(MessageBoxButton.YesNo));
        Assert.Equal(["Yes", "No", "Cancel"], Labels(MessageBoxButton.YesNoCancel));

        Assert.True(AppMessageDialog.ButtonsFor(MessageBoxButton.OK)[0].IsDefault);
        Assert.True(AppMessageDialog.ButtonsFor(MessageBoxButton.OK)[0].IsCancel);
        Assert.Equal(MessageBoxResult.Cancel, AppMessageDialog.ButtonsFor(MessageBoxButton.OKCancel)[1].Result);
        Assert.True(AppMessageDialog.ButtonsFor(MessageBoxButton.YesNo)[1].IsCancel);
        Assert.Equal(MessageBoxResult.Cancel, AppMessageDialog.ButtonsFor(MessageBoxButton.YesNoCancel)[2].Result);
    }

    [Theory]
    [InlineData(MessageBoxButton.OK, MessageBoxResult.OK)]
    [InlineData(MessageBoxButton.OKCancel, MessageBoxResult.Cancel)]
    [InlineData(MessageBoxButton.YesNo, MessageBoxResult.No)]
    [InlineData(MessageBoxButton.YesNoCancel, MessageBoxResult.Cancel)]
    public void CloseResult_MatchesNativeMessageBoxDismissBehavior(MessageBoxButton buttons, MessageBoxResult expected)
    {
        Assert.Equal(expected, AppMessageDialog.CloseResult(buttons));
    }

    [Fact]
    public void CloseResult_PrefersCustomCancelChoice()
    {
        var choices = new ThemedDialogButton[]
        {
            new() { Label = "Retry", ChoiceId = "retry", Result = MessageBoxResult.Yes, IsDefault = true },
            new() { Label = "Cancel", ChoiceId = "cancel", Result = MessageBoxResult.Cancel, IsCancel = true }
        };

        Assert.Equal(MessageBoxResult.Cancel, AppMessageDialog.CloseResult(MessageBoxButton.OK, choices));
    }

    [Fact]
    public void CanUseThemedDialog_IsFalseBeforeAppearanceInitialization()
    {
        Assert.False(AnchorFeeds.Services.AppearanceService.IsInitialized);
        Assert.False(AppMessageDialog.CanUseThemedDialog());
    }

    private static string[] Labels(MessageBoxButton buttons) =>
        AppMessageDialog.ButtonsFor(buttons).Select(button => button.Label).ToArray();
}
