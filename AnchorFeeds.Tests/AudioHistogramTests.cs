using AnchorFeeds.Models;
using AnchorFeeds.Services;
using Xunit;
using YamlDotNet.Serialization;

namespace AnchorFeeds.Tests;

public sealed class AudioHistogramTests
{
    [Fact]
    public void AppSettings_ShowAudioHistogram_DefaultsToTrue()
    {
        var settings = new AppSettings();
        Assert.True(settings.ShowAudioHistogram);
    }

    [Fact]
    public void Yaml_MissingShowAudioHistogram_KeepsDefaultTrue()
    {
        var settings = Deserialize("""
            output_dir: audio
            retention: 12 hours
            feed_sources:
            - name: Example
              url: https://example.com/feed.xml
              group: other
              update_period: inherit
            """);

        Assert.True(settings.ShowAudioHistogram);
        settings.Validate();
    }

    [Fact]
    public void AppSettings_AudioHistogramHeight_DefaultsTo52()
    {
        var settings = new AppSettings();
        Assert.Equal(AppSettings.DefaultAudioHistogramHeight, settings.AudioHistogramHeight);
        Assert.Equal(52, settings.AudioHistogramHeight);
    }

    [Fact]
    public void Yaml_MissingAudioHistogramHeight_KeepsDefault52()
    {
        var settings = Deserialize("""
            output_dir: audio
            retention: 12 hours
            feed_sources:
            - name: Example
              url: https://example.com/feed.xml
              group: other
              update_period: inherit
            """);

        Assert.Equal(AppSettings.DefaultAudioHistogramHeight, settings.AudioHistogramHeight);
        settings.Validate();
        Assert.Equal(52, settings.AudioHistogramHeight);
    }

    [Theory]
    [InlineData(24)]
    [InlineData(52)]
    [InlineData(96.5)]
    [InlineData(160)]
    public void Yaml_RoundTripsAudioHistogramHeight(double height)
    {
        var original = CreateValidSettings();
        original.AudioHistogramHeight = height;

        var serializer = new SerializerBuilder()
            .ConfigureDefaultValuesHandling(DefaultValuesHandling.OmitNull)
            .Build();
        var yaml = serializer.Serialize(original);
        Assert.Contains("audio_histogram_height:", yaml, StringComparison.Ordinal);

        var loaded = Deserialize(yaml);
        loaded.Validate();
        Assert.Equal(height, loaded.AudioHistogramHeight);
    }

    [Theory]
    [InlineData(10, 24)]
    [InlineData(23.9, 24)]
    [InlineData(160.1, 160)]
    [InlineData(400, 160)]
    public void Validate_ClampsAudioHistogramHeight(double stored, double expected)
    {
        var settings = CreateValidSettings();
        settings.AudioHistogramHeight = stored;
        settings.Validate();
        Assert.Equal(expected, settings.AudioHistogramHeight);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Validate_NonFiniteAudioHistogramHeight_ResetsToDefault(double stored)
    {
        var settings = CreateValidSettings();
        settings.AudioHistogramHeight = stored;
        settings.Validate();
        Assert.Equal(AppSettings.DefaultAudioHistogramHeight, settings.AudioHistogramHeight);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Yaml_RoundTripsShowAudioHistogram(bool enabled)
    {
        var original = CreateValidSettings();
        original.ShowAudioHistogram = enabled;

        var serializer = new SerializerBuilder()
            .ConfigureDefaultValuesHandling(DefaultValuesHandling.OmitNull)
            .Build();
        var yaml = serializer.Serialize(original);
        Assert.Contains("show_audio_histogram:", yaml, StringComparison.Ordinal);

        var loaded = Deserialize(yaml);
        loaded.Validate();
        Assert.Equal(enabled, loaded.ShowAudioHistogram);
    }

    [Fact]
    public void HideState_HideForArticle_ReappearsForADifferentArticle()
    {
        var hideState = new AudioHistogramHideState();
        hideState.HideForArticle(@"C:\audio\article-a\body.mp3");

        Assert.False(hideState.IsVisible(true, @"C:\audio\article-a\body.mp3"));
        Assert.True(hideState.IsVisible(true, @"C:\audio\article-b\body.mp3"));
        Assert.True(hideState.HasTemporaryHide);
    }

    [Fact]
    public void HideState_HideUntilRestart_StaysHiddenAcrossArticles()
    {
        var hideState = new AudioHistogramHideState();
        hideState.HideUntilRestart();

        Assert.False(hideState.IsVisible(true, @"C:\audio\article-a\body.mp3"));
        Assert.False(hideState.IsVisible(true, @"C:\audio\article-b\body.mp3"));
        Assert.True(hideState.HiddenUntilRestart);
    }

    [Fact]
    public void HideState_ClearTemporary_RestoresVisibilityWhenSettingEnabled()
    {
        var hideState = new AudioHistogramHideState();
        hideState.HideForArticle("article-a");
        hideState.HideUntilRestart();
        hideState.ClearTemporary();

        Assert.False(hideState.HasTemporaryHide);
        Assert.True(hideState.IsVisible(true, "article-a"));
        Assert.False(hideState.IsVisible(false, "article-a"));
    }

    [Fact]
    public void HideState_DisabledSetting_HidesRegardlessOfTemporaryState()
    {
        var hideState = new AudioHistogramHideState();
        Assert.False(hideState.IsVisible(false, "article-a"));
    }

    [Fact]
    public void Analyze_Silence_StaysNearBaseline()
    {
        var samples = new float[AudioSpectrum.DefaultFftSize];
        var bands = new float[AudioSpectrum.DefaultBandCount];

        AudioSpectrum.Analyze(samples, 24000, bands);

        Assert.All(bands, band => Assert.InRange(band, 0f, AudioSpectrum.QuietBaseline + 0.02f));
    }

    [Fact]
    public void Analyze_SineWave_PeaksInExpectedBand()
    {
        const int sampleRate = 24000;
        const float frequency = 1000f;
        var samples = new float[AudioSpectrum.DefaultFftSize];
        for (var i = 0; i < samples.Length; i++)
        {
            samples[i] = MathF.Sin(2f * MathF.PI * frequency * i / sampleRate);
        }

        var bands = new float[AudioSpectrum.DefaultBandCount];
        AudioSpectrum.Analyze(samples, sampleRate, bands);

        var peakIndex = 0;
        for (var i = 1; i < bands.Length; i++)
        {
            if (bands[i] > bands[peakIndex])
            {
                peakIndex = i;
            }
        }

        Assert.InRange(peakIndex, 8, 20);
        Assert.True(bands[peakIndex] > 0.2f);
    }

    [Fact]
    public void Smooth_AttackIsFasterThanDecay()
    {
        var rising = new[] { AudioSpectrum.QuietBaseline };
        var falling = new[] { 1f };
        AudioSpectrum.Smooth(rising, [1f]);
        AudioSpectrum.Smooth(falling, [AudioSpectrum.QuietBaseline]);

        var riseDelta = rising[0] - AudioSpectrum.QuietBaseline;
        var fallDelta = 1f - falling[0];
        Assert.True(riseDelta > fallDelta);
    }

    [Fact]
    public void Smooth_DecaySettlesToQuietBaseline()
    {
        var bands = new float[AudioSpectrum.DefaultBandCount];
        Array.Fill(bands, 1f);
        var baseline = new float[AudioSpectrum.DefaultBandCount];
        AudioSpectrum.FillBaseline(baseline);

        for (var i = 0; i < 80; i++)
        {
            AudioSpectrum.Smooth(bands, baseline);
        }

        Assert.True(AudioSpectrum.IsSettled(bands));
        Assert.All(bands, band => Assert.Equal(AudioSpectrum.QuietBaseline, band, 3));
    }

    [Fact]
    public void AnalyzePeak_ZeroPeak_UsesBaseline()
    {
        var bands = new float[8];
        AudioSpectrum.AnalyzePeak(0f, bands);
        Assert.All(bands, band => Assert.Equal(AudioSpectrum.QuietBaseline, band));
    }

    private static AppSettings Deserialize(string yaml)
    {
        var deserializer = new DeserializerBuilder()
            .IgnoreUnmatchedProperties()
            .Build();
        return deserializer.Deserialize<AppSettings>(yaml)
            ?? throw new InvalidDataException("YAML was empty.");
    }

    private static AppSettings CreateValidSettings() => new()
    {
        FeedSources = [FeedConfiguration.FromLegacyUrl("https://example.com/feed.xml")],
        OutputDirectory = "audio",
        Retention = "12 hours",
        AppearanceTheme = "light"
    };
}
