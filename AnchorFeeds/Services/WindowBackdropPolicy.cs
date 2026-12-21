namespace AnchorFeeds.Services;

/// <summary>
/// Windows DWM system backdrop values. Matches the documented WindowBackdropType /
/// DWM_SYSTEMBACKDROP_TYPE constants used with DwmSetWindowAttribute.
/// </summary>
public enum WindowBackdropType
{
    Auto = 0,
    None = 1,
    Mica = 2,
    Acrylic = 3,
    Tabbed = 4
}

/// <summary>
/// Chooses a real DWM backdrop when the OS supports it, otherwise a translucent or solid fallback.
/// </summary>
public static class WindowBackdropPolicy
{
    public const int Windows11Build = 22000;
    public const int AcrylicBuild = 22621;

    public static int ReadOsBuild()
    {
        if (!OperatingSystem.IsWindows())
        {
            return 0;
        }

        return Environment.OSVersion.Version.Build;
    }

    public static bool IsDwmAvailable() => OperatingSystem.IsWindows();

    public static string NormalizeRequest(string? requested)
    {
        var value = string.IsNullOrWhiteSpace(requested) ? "none" : requested.Trim().ToLowerInvariant();
        return value is "none" or "acrylic" or "mica" ? value : "none";
    }

    /// <summary>
    /// Returns <c>none</c>, <c>mica</c>, <c>acrylic</c>, or <c>translucent</c>.
    /// Windows 10 and hosts without DWM receive the translucent/solid fallback.
    /// Early Windows 11 builds that lack Acrylic use Mica instead.
    /// </summary>
    public static string Resolve(string? requested, int osBuild, bool dwmAvailable)
    {
        var mode = NormalizeRequest(requested);
        if (mode == "none")
        {
            return "none";
        }

        if (!dwmAvailable || osBuild < Windows11Build)
        {
            return "translucent";
        }

        if (mode == "mica")
        {
            return "mica";
        }

        return osBuild >= AcrylicBuild ? "acrylic" : "mica";
    }

    public static WindowBackdropType ToBackdropType(string effectiveMode) =>
        effectiveMode.Trim().ToLowerInvariant() switch
        {
            "mica" => WindowBackdropType.Mica,
            "acrylic" => WindowBackdropType.Acrylic,
            _ => WindowBackdropType.None
        };

    public static bool UsesSystemBackdrop(string effectiveMode) =>
        effectiveMode is "mica" or "acrylic";
}
