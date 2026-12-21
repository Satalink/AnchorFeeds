using AnchorFeeds.Models;
using Xunit;

namespace AnchorFeeds.Tests;

public sealed class TickerSettingsTests
{
    [Fact]
    public void Defaults_LeaveHideAfterDisplaysOff()
    {
        var settings = new TickerSettings();

        Assert.False(settings.HideAfterDisplays);
        Assert.Equal(TickerSettings.DefaultHideAfterDisplayCount, settings.HideAfterDisplayCount);
        settings.Validate();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1000)]
    public void Validate_RejectsInvalidHideAfterDisplayCount(int count)
    {
        var settings = new TickerSettings { HideAfterDisplayCount = count };

        var error = Assert.Throws<InvalidDataException>(settings.Validate);
        Assert.Contains("hide_after_display_count", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(999)]
    public void Validate_AcceptsPositiveHideAfterDisplayCount(int count)
    {
        var settings = new TickerSettings
        {
            HideAfterDisplays = true,
            HideAfterDisplayCount = count
        };

        settings.Validate();
    }
}
