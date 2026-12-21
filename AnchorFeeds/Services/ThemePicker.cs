using AnchorFeeds.Models;

namespace AnchorFeeds.Services;

public sealed record ThemeChoice(string Id, string DisplayName)
{
    public override string ToString() => DisplayName;
}

/// <summary>
/// Theme dropdown rules: a skin default theme is listed only while that skin is selected,
/// selecting a skin auto-selects its default palette, and Light/Dark/Charcoal/System Desktop
/// remain available as overrides.
/// </summary>
public sealed class ThemePicker
{
    public const string LightDisplayName = "Light";
    public const string DarkDisplayName = "Dark";
    public const string CharcoalDisplayName = "Charcoal";
    public const string SystemDesktopDisplayName = "System Desktop Theme";
    public const string CustomDisplayName = "Custom";

    public ThemePicker(string theme, string skin, bool includeCustom = false)
    {
        IncludeCustom = includeCustom ||
            (!string.IsNullOrWhiteSpace(theme) &&
             theme.Trim().Equals(ThemeCatalog.Custom, StringComparison.OrdinalIgnoreCase));
        CurrentSkin = SkinCatalog.Normalize(skin);
        StandardTheme = ThemeCatalog.IsStandard(theme)
            ? theme.Trim().ToLowerInvariant()
            : ThemeCatalog.Light;
        CurrentTheme = CoerceTheme(theme, CurrentSkin, IncludeCustom);
        if (ThemeCatalog.IsStandard(CurrentTheme))
        {
            StandardTheme = CurrentTheme;
        }
    }

    public bool IncludeCustom { get; private set; }
    public string CurrentSkin { get; private set; }
    public string CurrentTheme { get; private set; }
    public string StandardTheme { get; private set; }

    public IReadOnlyList<ThemeChoice> GetChoices() => GetChoices(CurrentSkin, IncludeCustom);

    public void EnableCustom() => IncludeCustom = true;

    public static IReadOnlyList<ThemeChoice> GetChoices(string skin, bool includeCustom)
    {
        var choices = new List<ThemeChoice>();
        var definition = SkinCatalog.ResolveOrDefault(skin);
        if (definition.HasDefaultTheme)
        {
            choices.Add(new ThemeChoice(definition.Id, definition.DisplayName));
        }

        choices.Add(new ThemeChoice(ThemeCatalog.Light, LightDisplayName));
        choices.Add(new ThemeChoice(ThemeCatalog.Dark, DarkDisplayName));
        choices.Add(new ThemeChoice(ThemeCatalog.Charcoal, CharcoalDisplayName));
        choices.Add(new ThemeChoice(ThemeCatalog.SystemDesktop, SystemDesktopDisplayName));
        if (includeCustom)
        {
            choices.Add(new ThemeChoice(ThemeCatalog.Custom, CustomDisplayName));
        }

        return choices;
    }

    public string SelectSkin(string skin)
    {
        CurrentSkin = SkinCatalog.Normalize(skin);
        var definition = SkinCatalog.ResolveOrDefault(CurrentSkin);
        CurrentTheme = definition.HasDefaultTheme ? definition.Id : StandardTheme;
        return CurrentTheme;
    }

    public string SelectTheme(string theme)
    {
        CurrentTheme = CoerceTheme(theme, CurrentSkin, IncludeCustom);
        if (ThemeCatalog.IsStandard(CurrentTheme))
        {
            StandardTheme = CurrentTheme;
        }

        return CurrentTheme;
    }

    public static string FallbackThemeForSkin(string? theme, string? skin)
    {
        var normalizedSkin = SkinCatalog.Normalize(skin);
        var definition = SkinCatalog.ResolveOrDefault(normalizedSkin);
        if (string.IsNullOrWhiteSpace(theme))
        {
            return definition.HasDefaultTheme ? definition.Id : ThemeCatalog.Light;
        }

        var normalizedTheme = theme.Trim().ToLowerInvariant();
        if (ThemeCatalog.IsStandard(normalizedTheme) ||
            normalizedTheme.Equals(ThemeCatalog.Custom, StringComparison.OrdinalIgnoreCase))
        {
            return normalizedTheme;
        }

        if (definition.HasDefaultTheme &&
            definition.Id.Equals(normalizedTheme, StringComparison.OrdinalIgnoreCase))
        {
            return definition.Id;
        }

        if (SkinCatalog.FindDefaultThemeSkin(normalizedTheme) is not null)
        {
            return definition.HasDefaultTheme ? definition.Id : ThemeCatalog.Light;
        }

        if (SkinCatalog.IsSupported(normalizedTheme))
        {
            return definition.HasDefaultTheme ? definition.Id : ThemeCatalog.Light;
        }

        // User skins are registered after settings load. Keep a skin-id theme until then.
        if (System.Text.RegularExpressions.Regex.IsMatch(normalizedTheme, "^[a-z0-9][a-z0-9._-]{0,63}$"))
        {
            return normalizedTheme;
        }

        return definition.HasDefaultTheme ? definition.Id : ThemeCatalog.Light;
    }

    private static string CoerceTheme(string? theme, string skin, bool includeCustom)
    {
        var choices = GetChoices(skin, includeCustom);
        if (!string.IsNullOrWhiteSpace(theme) &&
            choices.Any(choice => choice.Id.Equals(theme.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            return theme.Trim().ToLowerInvariant();
        }

        return FallbackThemeForSkin(theme, skin);
    }
}
