using AnchorFeeds.Models;
using AnchorFeeds.Services;
using Xunit;

namespace AnchorFeeds.Tests;

public sealed class TickerDisplayStateServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "AnchorFeedsTests", Guid.NewGuid().ToString("N"));
    private readonly string _statePath;

    public TickerDisplayStateServiceTests()
    {
        Directory.CreateDirectory(_directory);
        _statePath = Path.Combine(_directory, "ticker-display-state.json");
    }

    [Fact]
    public void ShouldShowOnTicker_IgnoresCountsWhenDisabled()
    {
        var service = new TickerDisplayStateService(_statePath);
        var path = ArticlePath("one.mp3");
        service.RecordDisplay(path);
        service.RecordDisplay(path);
        service.RecordDisplay(path);

        var settings = new TickerSettings
        {
            HideAfterDisplays = false,
            HideAfterDisplayCount = 1
        };

        Assert.True(service.ShouldShowOnTicker(path, settings));
    }

    [Fact]
    public void ShouldShowOnTicker_HidesAfterConfiguredRuns()
    {
        var service = new TickerDisplayStateService(_statePath);
        var path = ArticlePath("two.mp3");
        var settings = new TickerSettings
        {
            HideAfterDisplays = true,
            HideAfterDisplayCount = 2
        };

        Assert.True(service.ShouldShowOnTicker(path, settings));
        Assert.Equal(1, service.RecordDisplay(path));
        Assert.True(service.ShouldShowOnTicker(path, settings));
        Assert.Equal(2, service.RecordDisplay(path));
        Assert.False(service.ShouldShowOnTicker(path, settings));
    }

    [Fact]
    public void ChangingLimit_ReevaluatesWithoutResettingCounts()
    {
        var service = new TickerDisplayStateService(_statePath);
        var path = ArticlePath("three.mp3");
        service.RecordDisplay(path);
        service.RecordDisplay(path);

        var strict = new TickerSettings { HideAfterDisplays = true, HideAfterDisplayCount = 2 };
        var relaxed = new TickerSettings { HideAfterDisplays = true, HideAfterDisplayCount = 5 };

        Assert.False(service.ShouldShowOnTicker(path, strict));
        Assert.True(service.ShouldShowOnTicker(path, relaxed));
    }

    [Fact]
    public void Reset_AllowsHeadlineToShowAgain()
    {
        var service = new TickerDisplayStateService(_statePath);
        var path = ArticlePath("four.mp3");
        var settings = new TickerSettings { HideAfterDisplays = true, HideAfterDisplayCount = 1 };
        service.RecordDisplay(path);

        Assert.False(service.ShouldShowOnTicker(path, settings));
        service.Reset(path);
        Assert.Equal(0, service.GetCount(path));
        Assert.True(service.ShouldShowOnTicker(path, settings));
    }

    [Fact]
    public void Counts_PersistAcrossServiceRestarts()
    {
        var path = ArticlePath("five.mp3");
        var first = new TickerDisplayStateService(_statePath);
        first.RecordDisplay(path);
        first.RecordDisplay(path);

        var second = new TickerDisplayStateService(_statePath);
        Assert.Equal(2, second.GetCount(path));
        Assert.False(second.ShouldShowOnTicker(path, new TickerSettings
        {
            HideAfterDisplays = true,
            HideAfterDisplayCount = 2
        }));
    }

    [Fact]
    public void Prune_RemovesCountsForMissingArticles()
    {
        var service = new TickerDisplayStateService(_statePath);
        var kept = ArticlePath("kept.mp3");
        var removed = ArticlePath("removed.mp3");
        service.RecordDisplay(kept);
        service.RecordDisplay(removed);

        service.Prune([kept]);

        Assert.Equal(1, service.GetCount(kept));
        Assert.Equal(0, service.GetCount(removed));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, true);
        }
    }

    private string ArticlePath(string fileName) => Path.Combine(_directory, fileName);
}
