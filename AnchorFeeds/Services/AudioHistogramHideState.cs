namespace AnchorFeeds.Services;

/// <summary>
/// Session-only hide modes for the playbar audio histogram. Persisted
/// <c>show_audio_histogram</c> remains the long-term setting.
/// </summary>
public sealed class AudioHistogramHideState
{
    public bool HiddenUntilRestart { get; private set; }

    public string? HiddenArticleKey { get; private set; }

    public bool HasTemporaryHide => HiddenUntilRestart || HiddenArticleKey is not null;

    public bool IsVisible(bool settingEnabled, string? currentArticleKey)
    {
        if (!settingEnabled || HiddenUntilRestart)
        {
            return false;
        }

        if (HiddenArticleKey is null)
        {
            return true;
        }

        return !string.Equals(
            HiddenArticleKey,
            NormalizeArticleKey(currentArticleKey),
            StringComparison.OrdinalIgnoreCase);
    }

    public void HideForArticle(string? articleKey) =>
        HiddenArticleKey = NormalizeArticleKey(articleKey);

    public void HideUntilRestart() => HiddenUntilRestart = true;

    public void ClearTemporary()
    {
        HiddenUntilRestart = false;
        HiddenArticleKey = null;
    }

    internal static string NormalizeArticleKey(string? articleKey) =>
        string.IsNullOrWhiteSpace(articleKey) ? string.Empty : articleKey.Trim();
}
